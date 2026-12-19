namespace YszsTools.Models;

public sealed class LogFileItem
{
    public string Name { get; init; } = string.Empty;

    public string FullPath { get; init; } = string.Empty;

    public string SizeText { get; init; } = string.Empty;

    public string ModifiedText { get; init; } = string.Empty;

    public DateTime Modified { get; init; }

    public string MetaText => $"{SizeText} · {ModifiedText}";
}
