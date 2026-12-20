using System.Text.Json.Serialization;

namespace YszsTools.Models;

public sealed class ExtensionManifest
{
    public int SchemaVersion { get; set; } = 1;

    public bool Enabled { get; set; } = true;

    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Subtitle { get; set; } = string.Empty;

    public string Icon { get; set; } = string.Empty;

    public List<ExtensionSection> Sections { get; set; } = new();
}

public sealed class ExtensionSection
{
    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public List<string> Bullets { get; set; } = new();

    public List<ExtensionLink> Links { get; set; } = new();

    [JsonIgnore]
    public bool HasTitle => !string.IsNullOrWhiteSpace(Title);

    [JsonIgnore]
    public bool HasContent => !string.IsNullOrWhiteSpace(Content);

    [JsonIgnore]
    public bool HasBullets => Bullets.Count > 0;

    [JsonIgnore]
    public bool HasLinks => Links.Count > 0;
}

public sealed class ExtensionLink
{
    public string Title { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;
}

public sealed record LoadedExtension(string Key, string SourcePath, ExtensionManifest Manifest);

public sealed record ExtensionLoadIssue(string FilePath, string Message);

public sealed record ExtensionScanResult(
    IReadOnlyList<LoadedExtension> Extensions,
    IReadOnlyList<ExtensionLoadIssue> Issues,
    string Signature);
