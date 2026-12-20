using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using YszsTools.Models;
using YszsTools.Services;
using YszsTools.Views;

namespace YszsTools;

public partial class MainWindow : Window
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmcpRound = 2;

    private CalculatorWindow? _calculator;
    private readonly DispatcherTimer _extensionTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(1200),
    };
    private readonly Dictionary<string, LoadedExtension> _extensions = new(StringComparer.OrdinalIgnoreCase);
    private string _extensionSignature = "\0";
    private string? _selectedExtensionKey;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = AppInfo.Version;
        HomeNav.IsChecked = true;
        RefreshThemeGlyph();
        RefreshExtensions();
        _extensionTimer.Tick += ExtensionTimer_Tick;
        _extensionTimer.Start();
        Closed += (_, _) => _extensionTimer.Stop();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Windows 11 only; older systems return an error and keep square corners.
        var hwnd = new WindowInteropHelper(this).Handle;
        var preference = DwmcpRound;
        _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref preference, sizeof(int));
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string key })
            return;

        if (key.StartsWith("ext:", StringComparison.OrdinalIgnoreCase))
        {
            if (!_extensions.TryGetValue(key, out var extension))
                return;

            _selectedExtensionKey = key;
            ShowView(new ExtensionView(extension));
            return;
        }

        _selectedExtensionKey = null;
        Navigate(key);
    }

    private void Navigate(string key)
    {
        UserControl view = key switch
        {
            "Home" => new HomeView(),
            "Gold" => new GoldView(),
            "Expectation" => new ExpectationView(),
            "Codex" => new CodexView(),
            "Recipe" => new RecipeView(),
            "Block" => new BlockTrainingView(),
            _ => new LogView(),
        };

        ShowView(view);
    }

    private void ShowView(UserControl view)
    {
        var translate = new TranslateTransform(0, 10);
        view.RenderTransform = translate;
        view.Opacity = 0;
        ContentHost.Content = view;

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        };
        var slide = new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(240))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        };

        view.BeginAnimation(OpacityProperty, fade);
        translate.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private void ExtensionTimer_Tick(object? sender, EventArgs e)
    {
        RefreshExtensions();
    }

    private void RefreshExtensions()
    {
        var signature = ExtensionStorage.GetSignature();
        if (signature == _extensionSignature)
            return;

        var scan = ExtensionStorage.Scan();
        if (scan.Signature == _extensionSignature)
            return;

        _extensionSignature = scan.Signature;
        var selectedKey = _selectedExtensionKey;

        _extensions.Clear();
        ExtensionNavItems.Children.Clear();

        foreach (var extension in scan.Extensions)
        {
            _extensions[extension.Key] = extension;
            var radio = CreateExtensionNavRadio(extension);
            radio.Checked += Nav_Checked;
            ExtensionNavItems.Children.Add(radio);
        }

        ExtensionNavSection.Visibility = scan.Extensions.Count > 0 || scan.Issues.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (scan.Issues.Count > 0)
        {
            ExtensionIssueText.Text = $"{scan.Issues.Count} 个扩展未加载";
            ExtensionIssueText.ToolTip = string.Join(
                "\n\n",
                scan.Issues.Select(issue => $"{Path.GetFileName(issue.FilePath)}：{issue.Message}"));
            ExtensionIssueText.Visibility = Visibility.Visible;
        }
        else
        {
            ExtensionIssueText.Text = string.Empty;
            ExtensionIssueText.ToolTip = null;
            ExtensionIssueText.Visibility = Visibility.Collapsed;
        }

        if (selectedKey is null)
            return;

        var selectedRadio = ExtensionNavItems.Children
            .OfType<RadioButton>()
            .FirstOrDefault(radio => string.Equals(radio.Tag as string, selectedKey, StringComparison.OrdinalIgnoreCase));

        if (selectedRadio is not null)
            selectedRadio.IsChecked = true;
        else
            HomeNav.IsChecked = true;
    }

    private RadioButton CreateExtensionNavRadio(LoadedExtension extension)
    {
        var manifest = extension.Manifest;
        var icon = ExtensionIcon.Resolve(manifest.Icon);

        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
        };
        content.Children.Add(new TextBlock
        {
            Text = icon.Glyph,
            FontFamily = icon.FontFamily,
            FontSize = 15,
            VerticalAlignment = VerticalAlignment.Center,
        });
        content.Children.Add(new TextBlock
        {
            Text = manifest.Title,
            Margin = new Thickness(12, 0, 0, 0),
            FontSize = 13,
            MaxWidth = 130,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
        });

        var radio = new RadioButton
        {
            Style = (Style)FindResource("NavRadioStyle"),
            GroupName = "MainNav",
            Tag = extension.Key,
            Content = content,
        };

        radio.ToolTip = string.IsNullOrWhiteSpace(manifest.Subtitle)
            ? manifest.Title
            : $"{manifest.Title}\n{manifest.Subtitle}";

        return radio;
    }

    private void ThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        ThemeManager.Toggle();
        RefreshThemeGlyph();
    }

    private void CalculatorToggle_Click(object sender, RoutedEventArgs e)
    {
        if (_calculator is not null)
        {
            _calculator.Close();
            return;
        }

        var workArea = SystemParameters.WorkArea;
        var left = WindowState == WindowState.Maximized ? workArea.Right - 340 : Left + Width - 340;
        var top = WindowState == WindowState.Maximized ? workArea.Top + 120 : Top + 120;

        _calculator = new CalculatorWindow
        {
            Owner = this,
            Left = left,
            Top = top,
        };
        _calculator.Closed += (_, _) => _calculator = null;
        _calculator.Show();
    }

    private void RefreshThemeGlyph()
    {
        ThemeGlyph.Text = ThemeManager.IsDark ? "\uE706" : "\uE708";
        ThemeToggleButton.ToolTip = ThemeManager.IsDark ? "切换到浅色模式" : "切换到深色模式";
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        ToggleMaximize();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ToggleMaximize()
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
            MaxGlyph.Text = "\uE922";
        }
        else
        {
            WindowState = WindowState.Maximized;
            MaxGlyph.Text = "\uE923";
        }
    }
}
