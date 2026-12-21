using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace YszsTools.Services;

public static partial class RecipeImageStore
{
    public static string ImagesDirectory => PortableData.ImagesDirectory;

    public static string? Import(string sourcePath)
    {
        try
        {
            PortableData.EnsureMigrated();
            var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
            if (extension is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif" or ".tif" or ".tiff"))
                return null;

            Directory.CreateDirectory(ImagesDirectory);
            var fileName = $"{Guid.NewGuid():N}{extension}";
            File.Copy(sourcePath, Path.Combine(ImagesDirectory, fileName), overwrite: false);
            return fileName;
        }
        catch
        {
            return null;
        }
    }

    public static string? SavePng(BitmapSource image)
    {
        try
        {
            PortableData.EnsureMigrated();
            Directory.CreateDirectory(ImagesDirectory);
            var fileName = $"{Guid.NewGuid():N}.png";
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var stream = File.Create(Path.Combine(ImagesDirectory, fileName));
            encoder.Save(stream);
            return fileName;
        }
        catch
        {
            return null;
        }
    }

    public static void DeleteUserImage(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return;

        try
        {
            PortableData.EnsureMigrated();
            var safeName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeName) || !GeneratedFileNamePattern().IsMatch(safeName))
                return;

            var path = Path.Combine(ImagesDirectory, safeName);
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Cleanup is best-effort and must never block recipe editing.
        }
    }

    public static string? ResolvePath(string? fileName)
    {
        PortableData.EnsureMigrated();
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        var userPath = Path.Combine(ImagesDirectory, fileName);
        if (File.Exists(userPath))
            return userPath;

        var bundledPath = Path.Combine(AppContext.BaseDirectory, "Assets", "RecipeIcons", fileName);
        return File.Exists(bundledPath) ? bundledPath : null;
    }

    public static BitmapImage? Load(string? fileName)
    {
        var path = ResolvePath(fileName);
        if (path is null)
            return null;

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 320;
            image.UriSource = new Uri(path);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return null;
        }
    }

    [GeneratedRegex("^[0-9a-fA-F]{32}\\.[A-Za-z0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex GeneratedFileNamePattern();
}
