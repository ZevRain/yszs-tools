using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using YszsTools.Services;

namespace YszsTools.Views;

public partial class HomeView : UserControl
{
    public HomeView()
    {
        InitializeComponent();
        GitHubButtonText.Text = $"GitHub：{AppInfo.GitHubDisplay}";
        AuthorText.Text = AppInfo.Author;
        AiStatementText.Text = AppInfo.AiStatement;
    }

    private void GitHub_Click(object sender, RoutedEventArgs e)
    {
        OpenUrl(AppInfo.GitHubUrl);
    }

    private void Changelog_Click(object sender, RoutedEventArgs e)
    {
        var window = new ChangelogWindow { Owner = Window.GetWindow(this) };
        window.ShowDialog();
    }

    private static void OpenUrl(string url)
    {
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
            MessageBox.Show($"无法打开链接：{ex.Message}", "打开失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
