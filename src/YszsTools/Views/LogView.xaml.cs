using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class LogView : UserControl
{
    private List<LogEntry> _entries = new();
    private CancellationTokenSource? _loadCts;
    private bool _initialized;
    private bool _updatingFilters;

    public LogView()
    {
        InitializeComponent();
        AllFilter.IsChecked = true;
        _initialized = true;
        Unloaded += (_, _) => _loadCts?.Cancel();
        LoadFolder();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadFolder();
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LogStorage.EnsureDirectory();
            Process.Start(new ProcessStartInfo
            {
                FileName = LogStorage.LogsDirectory,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"无法打开日志文件夹：{ex.Message}",
                "打开失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "导入日志文件",
            Multiselect = true,
            Filter = "日志文件 (*.log;*.log.gz;*.txt;*.gz)|*.log;*.log.gz;*.txt;*.gz|所有文件 (*.*)|*.*",
        };

        if (dialog.ShowDialog() != true)
            return;

        var imported = new List<string>();
        var errors = new List<string>();
        string? existingPath = null;

        foreach (var source in dialog.FileNames)
        {
            var result = LogStorage.Import(source);
            if (!result.Success)
            {
                errors.Add($"{Path.GetFileName(source)}：{result.Error}");
            }
            else if (result.DestinationPath is not null)
            {
                if (result.AlreadyExists)
                    existingPath = result.DestinationPath;
                else
                    imported.Add(result.DestinationPath);
            }
        }

        if (errors.Count > 0)
        {
            MessageBox.Show(
                "以下文件无法读取，未加入日志文件夹：\n\n" + string.Join("\n", errors),
                "导入日志失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        var preferred = imported.Count > 0 ? imported[^1] : existingPath;
        LoadFolder(preferred);
    }

    private void LoadFolder(string? preferredPath = null)
    {
        var currentPath = preferredPath ?? (LogFileList.SelectedItem as LogFileItem)?.FullPath;
        var files = LogStorage.ScanValidFiles(out var skipped);

        LogFileList.ItemsSource = files;
        FileCountText.Text = $"{files.Count} 个";
        FolderStatusText.Text = skipped > 0
            ? $"已跳过 {skipped} 个无法读取的文件"
            : LogStorage.LogsDirectory;
        FolderStatusText.ToolTip = LogStorage.LogsDirectory;

        if (files.Count == 0)
        {
            _loadCts?.Cancel();
            _entries = new List<LogEntry>();
            LogList.ItemsSource = null;
            ShowNoFile("日志文件夹为空，点击右上角「导入日志」添加日志");
            return;
        }

        var target = currentPath is not null
            ? files.FirstOrDefault(file => string.Equals(file.FullPath, currentPath, StringComparison.OrdinalIgnoreCase))
            : null;
        target ??= files[0];
        LogFileList.SelectedItem = target;
    }

    private async void LogFileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LogFileList.SelectedItem is not LogFileItem file)
            return;

        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = new CancellationTokenSource();
        var token = _loadCts.Token;

        _entries = new List<LogEntry>();
        LogList.ItemsSource = null;
        VisibleCountText.Text = string.Empty;
        FilterPanel.IsEnabled = false;
        ClearFilterCounts();

        SelectedFileName.Text = file.Name;
        SelectedFileMeta.Text = $"{file.MetaText} · 正在读取…";
        EmptyText.Text = "正在读取日志…";
        EmptyText.Visibility = Visibility.Visible;

        try
        {
            var result = await Task.Run(() =>
            {
                if (!LogFileReader.TryRead(file.FullPath, out var text, out var error))
                    return (Entries: (List<LogEntry>?)null, Error: error);

                token.ThrowIfCancellationRequested();
                var entries = LogFileReader.Parse(text);
                return (Entries: entries, Error: string.Empty);
            }, token);

            if (token.IsCancellationRequested)
                return;

            if (result.Entries is null)
            {
                SelectedFileMeta.Text = $"{file.MetaText} · 无法读取";
                EmptyText.Text = $"无法读取该日志：{result.Error}";
                EmptyText.Visibility = Visibility.Visible;
                return;
            }

            _entries = result.Entries;
            SelectedFileMeta.Text = $"{file.MetaText} · 共 {_entries.Count} 行";
            FilterPanel.IsEnabled = true;
            UpdateFilterCounts();
            ApplyFilter();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void Filter_Toggled(object sender, RoutedEventArgs e)
    {
        if (!_initialized || _updatingFilters)
            return;

        _updatingFilters = true;
        try
        {
            if (ReferenceEquals(sender, AllFilter))
            {
                if (AllFilter.IsChecked == true)
                {
                    SetCategoryFilters(false);
                }
                else if (!AnyCategoryFilterChecked())
                {
                    AllFilter.IsChecked = true;
                }
            }
            else
            {
                if (AllFilter.IsChecked == true)
                    AllFilter.IsChecked = false;

                if (!AnyCategoryFilterChecked())
                    AllFilter.IsChecked = true;
            }
        }
        finally
        {
            _updatingFilters = false;
        }

        ApplyFilter();
    }

    private bool AnyCategoryFilterChecked()
    {
        return DeathFilter.IsChecked == true ||
               JoinLeaveFilter.IsChecked == true ||
               ChatFilter.IsChecked == true ||
               SystemFilter.IsChecked == true ||
               RecruitFilter.IsChecked == true ||
               OtherFilter.IsChecked == true;
    }

    private void SetCategoryFilters(bool value)
    {
        DeathFilter.IsChecked = value;
        JoinLeaveFilter.IsChecked = value;
        ChatFilter.IsChecked = value;
        SystemFilter.IsChecked = value;
        RecruitFilter.IsChecked = value;
        OtherFilter.IsChecked = value;
    }

    private void ApplyFilter()
    {
        List<LogEntry> filtered;

        if (AllFilter.IsChecked == true)
        {
            filtered = _entries;
        }
        else
        {
            var categories = new HashSet<LogCategory>();
            if (DeathFilter.IsChecked == true)
                categories.Add(LogCategory.Death);
            if (JoinLeaveFilter.IsChecked == true)
                categories.Add(LogCategory.JoinLeave);
            if (ChatFilter.IsChecked == true)
                categories.Add(LogCategory.Chat);
            if (SystemFilter.IsChecked == true)
                categories.Add(LogCategory.System);
            if (RecruitFilter.IsChecked == true)
                categories.Add(LogCategory.Recruit);
            if (OtherFilter.IsChecked == true)
                categories.Add(LogCategory.Other);

            filtered = categories.Count == 0
                ? _entries
                : _entries.Where(entry => categories.Contains(entry.Category)).ToList();
        }

        LogList.ItemsSource = filtered;
        VisibleCountText.Text = $"显示 {filtered.Count} / {_entries.Count} 行";

        if (filtered.Count == 0)
        {
            EmptyText.Text = _entries.Count == 0 ? "这个日志没有可显示的内容" : "当前筛选下没有日志";
            EmptyText.Visibility = Visibility.Visible;
        }
        else
        {
            EmptyText.Visibility = Visibility.Collapsed;
            LogList.ScrollIntoView(filtered[0]);
        }
    }

    private void UpdateFilterCounts()
    {
        AllFilter.Content = $"全部 {_entries.Count}";
        DeathFilter.Content = $"死亡 {Count(LogCategory.Death)}";
        JoinLeaveFilter.Content = $"进退游戏 {Count(LogCategory.JoinLeave)}";
        ChatFilter.Content = $"聊天 {Count(LogCategory.Chat)}";
        SystemFilter.Content = $"系统 {Count(LogCategory.System)}";
        RecruitFilter.Content = $"招募 {Count(LogCategory.Recruit)}";
        OtherFilter.Content = $"其他 {Count(LogCategory.Other)}";
    }

    private void ClearFilterCounts()
    {
        AllFilter.Content = "全部";
        DeathFilter.Content = "死亡";
        JoinLeaveFilter.Content = "进退游戏";
        ChatFilter.Content = "聊天";
        SystemFilter.Content = "系统";
        RecruitFilter.Content = "招募";
        OtherFilter.Content = "其他";
    }

    private int Count(LogCategory category) => _entries.Count(entry => entry.Category == category);

    private void ShowNoFile(string message)
    {
        SelectedFileName.Text = "未选择日志";
        SelectedFileMeta.Text = "从左侧选择日志文件，或点击右上角「导入日志」";
        VisibleCountText.Text = string.Empty;
        FilterPanel.IsEnabled = false;
        ClearFilterCounts();
        EmptyText.Text = message;
        EmptyText.Visibility = Visibility.Visible;
    }
}
