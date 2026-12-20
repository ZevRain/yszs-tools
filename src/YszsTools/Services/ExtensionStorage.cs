using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using YszsTools.Models;

namespace YszsTools.Services;

public static partial class ExtensionStorage
{
    private const long MaximumFileBytes = 512 * 1024;
    private const int MaximumTitleLength = 20;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string ExtensionsDirectory { get; } = ResolveExtensionsDirectory();

    public static string GetSignature()
    {
        try
        {
            Directory.CreateDirectory(ExtensionsDirectory);
            return string.Join(
                "\n",
                Directory
                    .EnumerateFiles(ExtensionsDirectory)
                    .Where(IsSupportedFile)
                    .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                    .Select(path =>
                    {
                        var info = new FileInfo(path);
                        return $"{info.FullName}|{info.Length}|{info.LastWriteTimeUtc.Ticks}";
                    }));
        }
        catch
        {
            return string.Empty;
        }
    }

    public static ExtensionScanResult Scan()
    {
        var issues = new List<ExtensionLoadIssue>();
        var extensions = new List<LoadedExtension>();
        var signatureParts = new List<string>();

        try
        {
            Directory.CreateDirectory(ExtensionsDirectory);
        }
        catch (Exception ex)
        {
            issues.Add(new ExtensionLoadIssue(ExtensionsDirectory, $"无法创建扩展目录：{ex.Message}"));
            return new ExtensionScanResult(extensions, issues, string.Empty);
        }

        List<string> files;
        try
        {
            files = Directory
                .EnumerateFiles(ExtensionsDirectory)
                .Where(IsSupportedFile)
                .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            issues.Add(new ExtensionLoadIssue(ExtensionsDirectory, $"无法读取扩展目录：{ex.Message}"));
            return new ExtensionScanResult(extensions, issues, string.Empty);
        }

        var usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in files)
        {
            try
            {
                var info = new FileInfo(path);
                signatureParts.Add($"{info.FullName}|{info.Length}|{info.LastWriteTimeUtc.Ticks}");

                if (info.Length > MaximumFileBytes)
                {
                    issues.Add(new ExtensionLoadIssue(path, "扩展文件超过 512 KB 限制"));
                    continue;
                }

                var manifest = JsonSerializer.Deserialize<ExtensionManifest>(
                    File.ReadAllText(path),
                    SerializerOptions);

                if (manifest is { Enabled: false })
                    continue;

                var validationError = Validate(manifest);
                if (validationError is not null)
                {
                    issues.Add(new ExtensionLoadIssue(path, validationError));
                    continue;
                }

                if (!usedIds.Add(manifest!.Id))
                {
                    issues.Add(new ExtensionLoadIssue(path, $"扩展 ID 重复：{manifest.Id}"));
                    continue;
                }

                extensions.Add(new LoadedExtension(
                    $"ext:{manifest.Id}",
                    path,
                    manifest));
            }
            catch (JsonException ex)
            {
                issues.Add(new ExtensionLoadIssue(path, $"JSON 格式错误：{ex.Message}"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                issues.Add(new ExtensionLoadIssue(path, $"无法读取扩展文件：{ex.Message}"));
            }
        }

        return new ExtensionScanResult(
            extensions,
            issues,
            string.Join("\n", signatureParts));
    }

    private static string? Validate(ExtensionManifest? manifest)
    {
        if (manifest is null)
            return "扩展内容为空";

        if (!manifest.Enabled)
            return "扩展已停用";

        if (manifest.SchemaVersion != 1)
            return $"不支持的 schemaVersion：{manifest.SchemaVersion}（当前仅支持 1）";

        manifest.Id = manifest.Id?.Trim() ?? string.Empty;
        manifest.Title = manifest.Title?.Trim() ?? string.Empty;
        manifest.Subtitle = manifest.Subtitle?.Trim() ?? string.Empty;
        manifest.Icon = manifest.Icon?.Trim() ?? string.Empty;
        manifest.Sections ??= new List<ExtensionSection>();

        if (!IdPattern().IsMatch(manifest.Id))
            return "id 只能包含字母、数字、点、下划线和连字符，且不能为空";

        if (string.IsNullOrWhiteSpace(manifest.Title))
            return "title 不能为空";

        if (manifest.Title.Length > MaximumTitleLength)
            return $"title 不能超过 {MaximumTitleLength} 个字符";

        if (manifest.Subtitle.Length > 200)
            return "subtitle 不能超过 200 个字符";

        if (manifest.Icon.Length > 16)
            return "icon 过长";

        if (manifest.Sections.Count > 30)
            return "sections 不能超过 30 个";

        foreach (var section in manifest.Sections)
        {
            if (section is null)
                return "sections 中不能包含 null";

            section.Title = section.Title?.Trim() ?? string.Empty;
            section.Content = section.Content?.Trim() ?? string.Empty;
            section.Bullets ??= new List<string>();
            section.Links ??= new List<ExtensionLink>();

            if (section.Title.Length > 40)
                return "section.title 不能超过 40 个字符";

            if (section.Content.Length > 8000)
                return "section.content 不能超过 8000 个字符";

            if (section.Bullets.Count > 20)
                return "section.bullets 不能超过 20 条";

            for (var i = 0; i < section.Bullets.Count; i++)
            {
                var bullet = section.Bullets[i]?.Trim() ?? string.Empty;
                if (bullet.Length == 0)
                    return "section.bullets 中不能包含空内容";
                if (bullet.Length > 500)
                    return "单条 bullet 不能超过 500 个字符";
                section.Bullets[i] = bullet;
            }

            if (section.Links.Count > 10)
                return "section.links 不能超过 10 个";

            foreach (var link in section.Links)
            {
                if (link is null)
                    return "section.links 中不能包含 null";

                link.Title = link.Title?.Trim() ?? string.Empty;
                link.Url = link.Url?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(link.Title))
                    return "link.title 不能为空";

                if (!Uri.TryCreate(link.Url, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    return $"link.url 仅支持 http 或 https：{link.Url}";
                }
            }
        }

        return null;
    }

    private static bool IsSupportedFile(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".yszext", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".json", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveExtensionsDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "src", "YszsTools")) &&
                File.Exists(Path.Combine(dir.FullName, "README.md")))
            {
                return Path.Combine(dir.FullName, "extensions");
            }

            dir = dir.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "extensions");
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();
}
