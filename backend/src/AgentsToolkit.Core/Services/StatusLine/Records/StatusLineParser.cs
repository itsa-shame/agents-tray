using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Services.StatusLine.Records;

/// <summary>Turns the JSON Claude Code passes to a status-line command into a <see cref="StatusRecord" />.</summary>
public static class StatusLineParser
{
    private const long MaxEpochSeconds = 253_402_300_799;

    public static StatusRecord? Parse(string json, string accountId, DateTimeOffset now)
    {
        using var document = JsonRead.TryParse(json);
        if (document is null || !document.RootElement.IsObject()) return null;

        var root = document.RootElement;
        var sessionId = root.Str("session_id");
        if (!Ids.IsSessionId(sessionId)) return null;

        var context = root.Obj("context_window");
        var limits = root.Obj("rate_limits");
        var model = root.Obj("model")?.Str("id");
        return new StatusRecord(
            sessionId!,
            AccountFromEnvironment(accountId),
            model is { Length: > 64 } ? model[..64] : model,
            context?.Num("used_percentage") is { } percent ? Math.Clamp(percent, 0, 100) : null,
            context?.Long("context_window_size") is { } size && size > 0 ? size : null,
            context?.Obj("current_usage") is { } usage ? ContextMath.UsedTokens(usage) : null,
            Window(limits, "five_hour"),
            Window(limits, "seven_day"),
            now,
            Cwd(root));
    }

    /// <summary>The subscription a session runs on, as the launcher put it in the environment.</summary>
    public static string AccountFromEnvironment(string? value)
    {
        return Ids.IsAccountId(value) ? value! : AccountsState.MainId;
    }

    private static RateWindow? Window(JsonElement? limits, string name)
    {
        if (limits?.Obj(name) is not { } window) return null;

        var used = window.Num("used_percentage");
        var resets = window.Num("resets_at");
        if (used is null || resets is not (> 0 and <= MaxEpochSeconds)) return null;

        return new RateWindow(Math.Clamp(used.Value, 0, 100),
            DateTimeOffset.FromUnixTimeSeconds((long)Math.Floor(resets.Value)));
    }

    private static string? Cwd(JsonElement root)
    {
        var cwd = SessionFileParser.CleanPath(root.Str("cwd") ?? root.Obj("workspace")?.Str("current_dir"));
        return cwd.Length > 0 ? cwd : null;
    }
}