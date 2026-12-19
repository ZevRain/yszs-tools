namespace YszsTools.Models;

public enum LogCategory
{
    Other,
    Chat,
    Death,
    JoinLeave,
    System,
    Recruit,
}

public sealed class LogEntry
{
    public string Time { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string RawLine { get; init; } = string.Empty;

    public LogCategory Category { get; init; }

    public string CategoryLabel => Category switch
    {
        LogCategory.Death => "死亡",
        LogCategory.JoinLeave => "进退游戏",
        LogCategory.Chat => "聊天",
        LogCategory.Recruit => "招募",
        LogCategory.System => "系统",
        _ => "其他",
    };
}
