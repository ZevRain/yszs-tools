using System.IO;
using System.Security.Cryptography;
using YszsTools.Models;

namespace YszsTools.Services;

public sealed record LogImportResult(bool Success, bool AlreadyExists, string? DestinationPath, string Error);

public static class LogStorage
{
    public static string LogsDirectory { get; } = ResolveLogsDirectory();

    public static void EnsureDirectory()
    {
        Directory.CreateDirectory(LogsDirectory);
    }

    public static List<LogFileItem> ScanValidFiles(out int skipped)
    {
        skipped = 0;
        var result = new List<LogFileItem>();

        try
        {
            EnsureDirectory();
        }
        catch
        {
            return result;
        }

        foreach (var path in Directory.EnumerateFiles(LogsDirectory))
        {
            if (!LogFileReader.IsSupportedFile(path))
                continue;

            if (!LogFileReader.TryRead(path, out _, out _))
            {
                skipped++;
                continue;
            }

            var info = new FileInfo(path);
            result.Add(new LogFileItem
            {
                Name = info.Name,
                FullPath = info.FullName,
                SizeText = FormatSize(info.Length),
                ModifiedText = info.LastWriteTime.ToString("yyyy-MM-dd HH:mm"),
                Modified = info.LastWriteTime,
            });
        }

        return result
            .OrderByDescending(item => item.Modified)
            .ThenBy(item => item.Name)
            .ToList();
    }

    public static LogImportResult Import(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            return new LogImportResult(false, false, null, "文件不存在");

        if (!LogFileReader.IsSupportedFile(sourcePath))
            return new LogImportResult(false, false, null, "不支持的文件格式（仅支持 .log、.txt、.log.gz）");

        if (!LogFileReader.TryRead(sourcePath, out _, out var error))
            return new LogImportResult(false, false, null, string.IsNullOrWhiteSpace(error) ? "无法读取" : error);

        try
        {
            EnsureDirectory();
            var fileName = Path.GetFileName(sourcePath);
            var destination = Path.Combine(LogsDirectory, fileName);

            if (File.Exists(destination))
            {
                if (FilesAreSame(sourcePath, destination))
                    return new LogImportResult(true, true, destination, string.Empty);

                var (stem, extension) = SplitLogName(fileName);
                for (var index = 2; ; index++)
                {
                    var candidate = Path.Combine(LogsDirectory, $"{stem} ({index}){extension}");
                    if (File.Exists(candidate))
                    {
                        if (FilesAreSame(sourcePath, candidate))
                            return new LogImportResult(true, true, candidate, string.Empty);
                        continue;
                    }

                    destination = candidate;
                    break;
                }
            }

            File.Copy(sourcePath, destination, overwrite: false);
            return new LogImportResult(true, false, destination, string.Empty);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new LogImportResult(false, false, null, ex.Message);
        }
    }

    private static string ResolveLogsDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src", "YszsTools")) &&
                File.Exists(Path.Combine(dir.FullName, "README.md")))
            {
                return Path.Combine(dir.FullName, "logs");
            }

            dir = dir.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "logs");
    }

    private static bool FilesAreSame(string first, string second)
    {
        try
        {
            var a = new FileInfo(first);
            var b = new FileInfo(second);
            if (a.Length != b.Length)
                return false;

            return GetHash(a.FullName) == GetHash(b.FullName);
        }
        catch
        {
            return false;
        }
    }

    private static string GetHash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static (string Stem, string Extension) SplitLogName(string fileName)
    {
        if (fileName.EndsWith(".log.gz", StringComparison.OrdinalIgnoreCase))
            return (fileName[..^7], ".log.gz");

        var extension = Path.GetExtension(fileName);
        return (Path.GetFileNameWithoutExtension(fileName), extension);
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";
        if (bytes < 1024 * 1024)
            return $"{bytes / 1024.0:0.#} KB";
        return $"{bytes / (1024.0 * 1024.0):0.##} MB";
    }
}
