using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using YszsTools.Models;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class ExtensionView : UserControl
{
    public ExtensionView(LoadedExtension extension)
    {
        InitializeComponent();

        var manifest = extension.Manifest;
        TitleText.Text = manifest.Title;
        SubtitleText.Text = string.IsNullOrWhiteSpace(manifest.Subtitle)
            ? "由扩展包自动添加的栏目"
            : manifest.Subtitle;

        var icon = ExtensionIcon.Resolve(manifest.Icon);
        HeaderIconText.Text = icon.Glyph;
        HeaderIconText.FontFamily = icon.FontFamily;

        SectionsList.ItemsSource = manifest.Sections;
        var isEmpty = manifest.Sections.Count == 0;
        EmptyState.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
        SectionsList.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string url })
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                Window.GetWindow(this),
                $"无法打开链接：{ex.Message}",
                "打开失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
