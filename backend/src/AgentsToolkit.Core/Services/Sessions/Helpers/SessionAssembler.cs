using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Helpers;

public static class SessionAssembler
{
    private const int PromptTitleLength = 80;

    /// <param name="folderAccountId">
    ///     The subscription whose folder holds the session file: the session's when neither the launch marker nor the
    ///     status line names one (a session started outside the tray).
    /// </param>
    public static ActiveSession Build(SessionFile file, TranscriptFacts? facts, StatusRecord? status,
        LaunchMarker? marker, string folderAccountId = AccountsState.MainId)
    {
        var (percent, used, window) = Context(facts, status);
        return new ActiveSession(
            file.Pid,
            file.SessionId,
            Title(file, facts),
            file.Status,
            file.Cwd,
            marker?.AccountId ?? status?.AccountId ?? folderAccountId,
            percent,
            used,
            window,
            status?.Model ?? facts?.Model,
            file.StartedAt,
            file.ProcStart);
    }

    private static string Title(SessionFile file, TranscriptFacts? facts)
    {
        if (file.NameIsCustom && file.Name.Length > 0) return file.Name;

        var candidates = new[]
        {
            facts?.AiTitle,
            FirstLine(facts?.LastPrompt),
            file.Name,
            ActiveSession.FolderNameOf(file.Cwd)
        };
        return candidates.FirstOrDefault(text => !string.IsNullOrWhiteSpace(text)) ?? file.SessionId;
    }

    private static string? FirstLine(string? text)
    {
        var line = text?.Split('\n', 2)[0].Trim();
        return line is { Length: > PromptTitleLength } ? line[..PromptTitleLength] + "…" : line;
    }

    private static (int? Percent, long? Used, long? Window) Context(TranscriptFacts? facts, StatusRecord? status)
    {
        if (status is not null && (status.ContextPercent is not null || status.UsedTokens is not null))
        {
            var percent = status.ContextPercent is { } exact
                ? (int)Math.Round(Math.Clamp(exact, 0, 100), MidpointRounding.AwayFromZero)
                : ContextMath.Percent(status.UsedTokens, status.ContextWindowSize);
            return (percent, status.UsedTokens, status.ContextWindowSize);
        }

        if (facts?.UsedTokens is not { } used) return (null, null, null);

        var window = ContextMath.WindowFor(facts.Model, used);
        return (ContextMath.Percent(used, window), window is null ? null : used, window);
    }
}