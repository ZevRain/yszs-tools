using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;
using YszsTools.Services;
using YszsTools.Views;

namespace YszsTools;

public partial class MainWindow : Window
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmcpRound = 2;

    private CalculatorWindow? _calculator;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = AppInfo.Version;
        HomeNav.IsChecked = true;
        RefreshThemeGlyph();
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
        if (sender is FrameworkElement { Tag: string key })
            Navigate(key);
    }

    private void Navigate(string key)
    {
        UserControl view = key switch
        {
            "Home" => new HomeView(),
            "Gold" => new GoldView(),
            "Expectation" => new ExpectationView(),
            "Recipe" => new RecipeView(),
            "Block" => new BlockTrainingView(),
            _ => new LogView(),
        };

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
