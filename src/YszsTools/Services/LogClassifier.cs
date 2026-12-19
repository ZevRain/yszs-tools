using System.Text.RegularExpressions;
using YszsTools.Models;

namespace YszsTools.Services;

public static class LogClassifier
{
    private static readonly Regex TimestampRegex = new(@"^\[(\d{1,2}:\d{2}:\d{2})\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex PrefixRegex = new(@"^(?:\[[^\]]+\]\s*)+:\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex ColorCodeRegex = new("§[0-9a-fk-or]", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex TrailingMultiplierRegex = new(@"\s*\[x\d+\]\s*$", RegexOptions.Compiled);
    private static readonly Regex JoinLeaveRegex = new(
        @"^(?:.+?\s+(?:joined|left) the game|.+?(?:加入了?游戏|离开了?游戏|退出了?游戏|上线了|下线了))(?:\s*\[x\d+\])?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex RecruitRegex = new(
        @"^[^\s]{1,3}\s*招募[:：]|副本招募信息|\(点击屏蔽招募\)",
        RegexOptions.Compiled);
    private static readonly Regex DeathStrongRegex = new(
        @"结束了他自己的生命|死了$|而亡$|摔死$|从高处摔了下来|死在了|死于|成为了.*的养分",
        RegexOptions.Compiled);
    private static readonly Regex PassiveDeathRegex = new(@"^[^被]{1,40}被", RegexOptions.Compiled);
    private static readonly Regex DeathBlacklistRegex = new(
        @"^[㈩\[\(【\-]|：|: |战利品被|玩家获得|被摧毁了|重新登陆|队内所有队员|次伤害|总伤害值|%|赫勒|招募|当前所发布|冷却中|汲取养分|周常奖励|护盾被|被击破|被破除|已被治疗|被施加|已被沉默|被重新分配|被共同分摊|被你的身躯抵挡|踢出小队|队伍已被接受|请求与你交易|退出小队|退出了小队|退出队伍|退出了队伍",
        RegexOptions.Compiled);

    public static LogEntry Classify(string rawLine)
    {
        var raw = rawLine.TrimEnd('\r');
        var time = string.Empty;
        var rest = raw;

        var timestamp = TimestampRegex.Match(raw);
        if (timestamp.Success)
        {
            time = timestamp.Groups[1].Value;
            rest = timestamp.Groups[2].Value;
        }

        var message = rest;
        var prefix = PrefixRegex.Match(rest);
        if (prefix.Success)
            message = prefix.Groups[1].Value;

        var chatIndex = message.IndexOf("[CHAT]", StringComparison.Ordinal);
        if (chatIndex >= 0)
        {
            var body = message[(chatIndex + 6)..].TrimStart();
            var display = ColorCodeRegex.Replace(body, string.Empty).Trim();
            var clean = TrailingMultiplierRegex.Replace(display, string.Empty).Trim();

            return new LogEntry
            {
                Time = time,
                Content = display,
                RawLine = raw,
                Category = ClassifyChat(clean),
            };
        }

        var other = ColorCodeRegex.Replace(message, string.Empty).Trim();
        return new LogEntry
        {
            Time = time,
            Content = other,
            RawLine = raw,
            Category = IsJoinLeave(other) ? LogCategory.JoinLeave : LogCategory.Other,
        };
    }

    private static LogCategory ClassifyChat(string clean)
    {
        if (RecruitRegex.IsMatch(clean))
            return LogCategory.Recruit;

        if (IsJoinLeave(clean))
            return LogCategory.JoinLeave;

        if (IsDeathMessage(clean))
            return LogCategory.Death;

        if (IsPlayerChat(clean))
            return LogCategory.Chat;

        if (IsSystemMessage(clean))
            return LogCategory.System;

        return LogCategory.System;
    }

    private static bool IsJoinLeave(string clean)
    {
        if (clean.Contains(": ") || clean.Contains('：') || clean.StartsWith("㈩"))
            return false;

        return JoinLeaveRegex.IsMatch(clean);
    }

    private static bool IsPlayerChat(string clean)
    {
        return clean.StartsWith("㈩") && (clean.Contains(": ") || clean.Contains('：'));
    }

    private static bool IsDeathMessage(string clean)
    {
        if (string.IsNullOrWhiteSpace(clean) || DeathBlacklistRegex.IsMatch(clean))
            return false;

        if (DeathStrongRegex.IsMatch(clean))
            return true;

        return PassiveDeathRegex.IsMatch(clean);
    }

    private static bool IsSystemMessage(string clean)
    {
        if (clean.StartsWith("[ 系统 ]") ||
            clean.StartsWith("[!]") ||
            clean.StartsWith("[公告]") ||
            clean.StartsWith("[DungeonPlus]") ||
            clean.StartsWith("(队内播报)"))
        {
            return true;
        }

        if (clean.Contains("战利品") ||
            clean.Contains("玩家获得") ||
            clean.Contains("次伤害") ||
            clean.Contains("总伤害值") ||
            clean.Contains("%") ||
            clean.Contains("冷却中") ||
            clean.Contains("周常奖励") ||
            clean.Contains("退出小队") ||
            clean.Contains("退出了小队") ||
            clean.Contains("重新登陆") ||
            clean.Contains("队内所有队员") ||
            clean.Contains("当前所发布") ||
            clean.Contains("请求与你交易") ||
            clean.Contains("成功提取") ||
            clean.Contains("开启了"))
        {
            return true;
        }

        return clean.StartsWith("- ") || clean.StartsWith(" - ");
    }
}
