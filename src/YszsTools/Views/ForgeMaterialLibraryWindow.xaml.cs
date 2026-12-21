using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class ForgeMaterialLibraryWindow : Window
{
    private const string ImageFilter = "图片文件 (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif";

    private readonly List<ForgeMaterial> _materials;
    private readonly HashSet<string> _pendingImages = new(StringComparer.OrdinalIgnoreCase);
    private ForgeMaterial? _working;
    private bool _isNew;

    public bool Changed { get; private set; }

    public ForgeMaterialLibraryWindow()
    {
        InitializeComponent();
        _materials = ForgeStore.LoadMaterials();
        RefreshList();
        MaterialsList.SelectedIndex = 0;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshList(MaterialsList.SelectedItem as ForgeMaterial);
    }

    private void RefreshList(ForgeMaterial? keepSelected = null)
    {
        var term = SearchBox.Text?.Trim() ?? string.Empty;
        var filtered = _materials
            .Where(material =>
                term.Length == 0 ||
                material.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                material.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(material => material.IsCustom ? 1 : 0)
            .ThenBy(material => material.Name, StringComparer.CurrentCulture)
            .ToList();

        MaterialsList.ItemsSource = filtered;
        CountText.Text = $"共 {_materials.Count} 种基础材料 · 自定义 {_materials.Count(material => material.IsCustom)} 种";

        if (keepSelected is not null)
        {
            MaterialsList.SelectedItem = filtered.FirstOrDefault(material => material.Id == keepSelected.Id);
        }
    }

    private void MaterialsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MaterialsList.SelectedItem is not ForgeMaterial material)
            return;

        DiscardPendingImages();
        _isNew = false;
        _working = material.Clone();
        FormTitle.Text = material.Name;
        SourceHint.Text = material.IsCustom ? "自定义材料，可修改名称、介绍和图片" : "Wiki 内置材料，可补充介绍与图片";
        NameBox.Text = material.Name;
        NameBox.IsReadOnly = !material.IsCustom;
        DescriptionBox.Text = material.Description;
        DeleteButton.IsEnabled = material.IsCustom;
        DeleteButton.Visibility = material.IsCustom ? Visibility.Visible : Visibility.Collapsed;
        SaveButton.Content = "保存修改";
        StatusText.Text = string.Empty;
        UpdateImage();
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        DiscardPendingImages();
        _isNew = true;
        _working = new ForgeMaterial
        {
            Id = Guid.NewGuid(),
            IsCustom = true,
            Description = "自定义扩展的基础锻造材料。",
        };

        MaterialsList.SelectedItem = null;
        FormTitle.Text = "新增材料";
        SourceHint.Text = "添加到初级材料库后，可在自定义锻造配方中直接选取";
        NameBox.Text = string.Empty;
        NameBox.IsReadOnly = false;
        DescriptionBox.Text = _working.Description;
        DeleteButton.Visibility = Visibility.Collapsed;
        SaveButton.Content = "添加到材料库";
        StatusText.Text = "填写名称后点击添加";
        UpdateImage();
        NameBox.Focus();
    }

    private void PickImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择材料图片",
            Filter = ImageFilter,
        };

        if (dialog.ShowDialog(this) != true || _working is null)
            return;

        var processingChoice = AskImageProcessingChoice();
        if (processingChoice is null)
            return;

        string? imported;
        if (processingChoice == true)
        {
            imported = ImageProcessor.ProcessAndSave(dialog.FileName);
            if (imported is null)
            {
                MessageBox.Show(
                    this,
                    "图片处理失败，请确认文件是可读取的常见图片格式。",
                    "处理失败",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }
        else
        {
            imported = RecipeImageStore.Import(dialog.FileName);
            if (imported is null)
                return;
        }

        ReplacePendingImage(imported);
        UpdateImage();
        StatusText.Text = processingChoice == true
            ? "已去背并保存为 128×128 PNG"
            : "已按原图添加到资源目录";
    }

    private bool? AskImageProcessingChoice()
    {
        var result = MessageBox.Show(
            this,
            "是否对这张图片进行自动处理？\n\n是：去除纯色背景并输出为 128×128 透明 PNG\n否：按原图添加",
            "添加图片",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        return result switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null,
        };
    }

    private void ClearImage_Click(object sender, RoutedEventArgs e)
    {
        if (_working is null)
            return;

        if (_pendingImages.Contains(_working.ImageFile))
        {
            RecipeImageStore.DeleteUserImage(_working.ImageFile);
            _pendingImages.Remove(_working.ImageFile);
        }

        _working.ImageFile = string.Empty;
        UpdateImage();
    }

    private void OpenImageFolder_Click(object sender, RoutedEventArgs e)
    {
        var imagePath = RecipeImageStore.ResolvePath(_working?.ImageFile);
        var directory = imagePath is null
            ? RecipeImageStore.ImagesDirectory
            : Path.GetDirectoryName(imagePath);

        if (string.IsNullOrWhiteSpace(directory))
            directory = RecipeImageStore.ImagesDirectory;

        try
        {
            Directory.CreateDirectory(directory);
            Process.Start(new ProcessStartInfo
            {
                FileName = directory,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"无法打开图片目录：{ex.Message}",
                "打开失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void ReplacePendingImage(string newImageFile)
    {
        if (_working is null)
            return;

        if (_pendingImages.Contains(_working.ImageFile) &&
            !string.Equals(_working.ImageFile, newImageFile, StringComparison.OrdinalIgnoreCase))
        {
            RecipeImageStore.DeleteUserImage(_working.ImageFile);
            _pendingImages.Remove(_working.ImageFile);
        }

        _working.ImageFile = newImageFile;
        _pendingImages.Add(newImageFile);
    }

    private void DiscardPendingImages()
    {
        foreach (var fileName in _pendingImages)
            RecipeImageStore.DeleteUserImage(fileName);

        _pendingImages.Clear();
    }

    protected override void OnClosed(EventArgs e)
    {
        DiscardPendingImages();
        base.OnClosed(e);
    }

    private void UpdateImage()
    {
        var image = RecipeImageStore.Load(_working?.ImageFile);
        MaterialImage.Source = image;
        ImagePlaceholder.Visibility = image is null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_working is null)
            return;

        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            NameBox.Focus();
            StatusText.Text = "材料名称不能为空";
            return;
        }

        if (_materials.Any(material =>
                material.Id != _working.Id &&
                string.Equals(material.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            NameBox.Focus();
            NameBox.SelectAll();
            StatusText.Text = "已存在同名材料";
            return;
        }

        _working.Name = name;
        _working.Description = DescriptionBox.Text.Trim();

        if (_isNew)
        {
            _materials.Add(_working);
        }
        else
        {
            var existing = _materials.FirstOrDefault(material => material.Id == _working.Id);
            if (existing is not null)
            {
                var previousImage = existing.ImageFile;
                existing.Name = _working.Name;
                existing.Description = _working.Description;
                existing.ImageFile = _working.ImageFile;
                if (!string.Equals(previousImage, _working.ImageFile, StringComparison.OrdinalIgnoreCase))
                    RecipeImageStore.DeleteUserImage(previousImage);
            }
        }

        _pendingImages.Remove(_working.ImageFile);
        DiscardPendingImages();
        ForgeStore.SaveMaterials(_materials);
        Changed = true;
        _isNew = false;
        StatusText.Text = "已保存到初级材料库";
        RefreshList(_working);
        MaterialsList.SelectedItem = _materials.FirstOrDefault(material => material.Id == _working.Id);
        SaveButton.Content = "保存修改";
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_working is null || _working.IsCustom is false)
            return;

        var confirm = MessageBox.Show(
            this,
            $"确定从材料库删除「{_working.Name}」吗？\n已有配方中的文字不会被自动修改。",
            "删除材料",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
            return;

        _materials.RemoveAll(material => material.Id == _working.Id);
        DiscardPendingImages();
        RecipeImageStore.DeleteUserImage(_working.ImageFile);
        ForgeStore.SaveMaterials(_materials);
        Changed = true;
        RefreshList();
        MaterialsList.SelectedIndex = 0;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
