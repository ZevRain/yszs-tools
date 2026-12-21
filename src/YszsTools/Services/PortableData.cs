using System.IO;
using System.Threading;

namespace YszsTools.Services;

public static class PortableData
{
    private static int _migrationStarted;

    public static string AssetsDirectory { get; } = ResolveAssetsDirectory();

    public static string ForgeDirectory => Path.Combine(AssetsDirectory, "Forge");

    public static string ImagesDirectory => Path.Combine(AssetsDirectory, "RecipeIcons");

    public static string LegacyRootDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YszsTools");

    public static void EnsureMigrated()
    {
        if (Interlocked.Exchange(ref _migrationStarted, 1) == 1)
            return;

        try
        {
            Directory.CreateDirectory(ForgeDirectory);
            Directory.CreateDirectory(ImagesDirectory);

            CopyMissingFiles(
                Path.Combine(ResolveProjectRoot(), "recipes", "forge"),
                ForgeDirectory);
            CopyMissingFiles(
                Path.Combine(ResolveProjectRoot(), "recipes", "images"),
                ImagesDirectory);
            CopyMissingFiles(
                Path.Combine(AssetsDirectory, "RecipeIcons", "User"),
                ImagesDirectory);

            var previousData = Path.Combine(ResolveProjectRoot(), "data");
            CopyMissingFiles(
                Path.Combine(previousData, "forge"),
                ForgeDirectory);
            CopyMissingFiles(
                Path.Combine(previousData, "images"),
                ImagesDirectory);

            var legacyForge = Path.Combine(LegacyRootDirectory, "forge");
            CopyMissingFiles(legacyForge, ForgeDirectory);

            var legacyImages = Path.Combine(LegacyRootDirectory, "recipes", "images");
            CopyMissingFiles(legacyImages, ImagesDirectory);
        }
        catch
        {
            // Migration is best-effort; the original AppData files remain untouched.
        }
    }

    private static string ResolveAssetsDirectory()
    {
        var projectRoot = ResolveProjectRoot();
        var candidate = Directory.Exists(Path.Combine(projectRoot, "src", "YszsTools"))
            ? Path.Combine(projectRoot, "src", "YszsTools", "Assets")
            : Path.Combine(AppContext.BaseDirectory, "Assets");

        try
        {
            Directory.CreateDirectory(candidate);
            var probe = Path.Combine(candidate, $".write-test-{Guid.NewGuid():N}");
            File.WriteAllText(probe, string.Empty);
            File.Delete(probe);
            return candidate;
        }
        catch
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "YszsTools");
        }
    }

    private static string ResolveProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "src", "YszsTools")) &&
                File.Exists(Path.Combine(directory.FullName, "README.md")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return AppContext.BaseDirectory;
    }

    private static void CopyMissingFiles(string sourceDirectory, string destinationDirectory)
    {
        if (!Directory.Exists(sourceDirectory))
            return;

        Directory.CreateDirectory(destinationDirectory);
        foreach (var source in Directory.EnumerateFiles(sourceDirectory))
        {
            var destination = Path.Combine(destinationDirectory, Path.GetFileName(source));
            if (!File.Exists(destination))
                File.Copy(source, destination);
        }
    }
}
