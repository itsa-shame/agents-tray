using AgentsTray.Domain.Config;
using AgentsTray.Domain.Folders;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Common.Text;
using AgentsTray.WinUI.Components.Card.Helpers;
using AgentsTray.WinUI.Components.Folders.Models;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Folders.Helpers;

/// <summary>
///     A folder mapping in words (docs/protocol/types.md, FolderState): a problem first, then the conflicts, then what
///     the synchronization does; the progress of a download or the first pass as files and bytes, and as a fraction for
///     a bar. The Machines page's table, its details and the card's launch line use these; the same rules in the three
///     clients.
/// </summary>
public static class FolderStates
{
    /// <summary>
    ///     The state column: its text and how much it wants the user. A branch that moved on both sides counts with the
    ///     conflicts (FolderMarks: the card's mark follows the same order).
    /// </summary>
    public static FolderStatus Status(FolderState folder, Texts texts)
    {
        if (folder.Activity == FolderActivity.Paused) return new FolderStatus(texts.FolderPausedState, StateLevel.Caution);
        if (folder.Problems.Any(problem => !FolderMarks.IsDiverged(problem)))
            return new FolderStatus(texts.FolderProblemState, StateLevel.Critical);
        if (FolderMarks.ToResolve(folder) is var count and > 0)
            return new FolderStatus(texts.ConflictCount(count), StateLevel.Critical);

        return folder.Activity switch
        {
            FolderActivity.Preparing => new FolderStatus(PreparingText(folder, texts), StateLevel.Busy),
            FolderActivity.FirstPass => new FolderStatus(
                Progress(folder.Progress, texts) is { } progress
                    ? Texts.Fill(texts.FolderFirstPass, progress)
                    : texts.FolderCopying, StateLevel.Busy),
            FolderActivity.Syncing => new FolderStatus(texts.FolderSyncing, StateLevel.Busy),
            FolderActivity.Stopped => new FolderStatus(texts.FolderStoppedState, StateLevel.Critical),
            _ => new FolderStatus(texts.FolderInStep, StateLevel.Normal)
        };
    }

    /// <summary>What a preparing mapping waits for: Mutagen's download (with its progress), the session, the history.</summary>
    public static string PreparingText(FolderState folder, Texts texts)
    {
        return folder.Preparing switch
        {
            FolderPreparation.Download => Texts.Fill(texts.FolderPreparingDownload,
                Progress(folder.Progress, texts) ?? "…"),
            FolderPreparation.History => texts.FolderPreparingHistory,
            _ => texts.FolderPreparingConnecting
        };
    }

    /// <summary>
    ///     "files: 120 of 300 · 3.4 MB of 12 MB"; a download counts bytes only; null without progress. A total the
    ///     backend does not know yet is left out ("files: 120").
    /// </summary>
    public static string? Progress(FolderProgress? progress, Texts texts)
    {
        if (progress is null) return null;

        var parts = new List<string>();
        if (progress.Files > 0 || progress.TotalFiles is > 0)
            parts.Add(progress.TotalFiles is { } total
                ? Texts.Fill(texts.ProgressFiles, progress.Files, total)
                : Texts.Fill(texts.ProgressFilesSoFar, progress.Files));

        if (progress.Bytes > 0 || progress.TotalBytes is > 0)
            parts.Add(progress.TotalBytes is { } totalBytes
                ? Texts.Fill(texts.ProgressBytes, Size(progress.Bytes, texts.Language), Size(totalBytes, texts.Language))
                : Size(progress.Bytes, texts.Language));

        return parts.Count > 0 ? string.Join(" · ", parts) : null;
    }

    /// <summary>How far, 0 to 100, by bytes when their total is known, else by files; null when neither total is.</summary>
    public static double? Percent(FolderProgress? progress)
    {
        if (progress is null) return null;
        if (progress.TotalBytes is { } bytes && bytes > 0) return Math.Clamp(100.0 * progress.Bytes / bytes, 0, 100);
        if (progress.TotalFiles is { } files && files > 0) return Math.Clamp(100.0 * progress.Files / files, 0, 100);

        return null;
    }

    /// <summary>A mapping a launch waits for: preparing or in its first pass.</summary>
    public static bool IsBeforeFirstPassEnd(FolderState folder)
    {
        return folder.Activity is FolderActivity.Preparing or FolderActivity.FirstPass;
    }

    /// <summary>"history synced 2m ago"; null before the first exchange.</summary>
    public static string? ExchangedText(FolderState folder, Texts texts, DateTimeOffset now)
    {
        return folder.ExchangedAt is { } at
            ? Texts.Fill(texts.HistoryExchanged, Formatting.Duration(now - at, texts.Language))
            : null;
    }

    private static string Size(long bytes, Language language)
    {
        return Formatting.Size(bytes, language);
    }
}
