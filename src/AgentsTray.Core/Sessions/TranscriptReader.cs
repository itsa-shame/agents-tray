using System.Text.Json;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Sessions;

/// <param name="Cwd">The newest folder the session worked in.</param>
/// <param name="StartCwd">The folder the session started in (where it is resumed).</param>
/// <param name="FirstPrompt">The first prompt the user typed (searched next to the title).</param>
public sealed record TranscriptFacts(
    long? UsedTokens,
    string? Model,
    string AiTitle,
    string? Cwd,
    DateTimeOffset? LastTimestamp,
    string? LastPrompt,
    string? StartCwd = null,
    string? FirstPrompt = null)
{
    public static readonly TranscriptFacts Empty = new(null, null, "", null, null, null);
}

/// <summary>What the start of a transcript says: the folder it started in and the first typed prompt.</summary>
public sealed record TranscriptHead(string? StartCwd, string? FirstPrompt);

/// <summary>Reads the facts the card needs from the end of a Claude Code transcript (.jsonl).</summary>
public static class TranscriptReader
{
    // A transcript's tail can be mostly large request blobs, so it is read in
    // growing slices until the last reply and the title turn up.
    private static readonly int[] DefaultTailLimits = [512 * 1024, 4 * 1024 * 1024, 16 * 1024 * 1024];
    private const int DefaultHeadBytes = 2 * 1024 * 1024;
    private const int PromptLength = 1000;

    private static readonly HashSet<char> StatusGlyphs = [.. "◐◑◒◓✳✻✽✶✢·*"];

    public static TranscriptFacts Read(string path, IReadOnlyList<int>? tailLimits = null)
    {
        var facts = TranscriptFacts.Empty;
        foreach (var limit in tailLimits ?? DefaultTailLimits)
        {
            IReadOnlyList<string> lines;
            long size;
            try
            {
                (lines, size) = TailReader.Read(path, limit);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return facts;
            }

            facts = FromLines(lines);
            if ((facts.UsedTokens is not null && facts.AiTitle.Length > 0) || size <= limit)
            {
                break;
            }
        }

        var head = ReadHead(path);
        return facts with { StartCwd = head.StartCwd, FirstPrompt = head.FirstPrompt };
    }

    /// <summary>
    /// The first folder recorded in the transcript. A session can move elsewhere later (its shell
    /// changes directory), but it belongs to, and is resumed in, the folder it started in.
    /// </summary>
    public static string? ReadStartCwd(string path, int maxBytes = DefaultHeadBytes) => ReadHead(path, maxBytes).StartCwd;

    /// <summary>The starting folder and the first typed prompt, from the first <paramref name="maxBytes"/> of the transcript.</summary>
    public static TranscriptHead ReadHead(string path, int maxBytes = DefaultHeadBytes)
    {
        string? cwd = null;
        string? prompt = null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
            long consumed = 0;
            while ((cwd is null || prompt is null) && reader.ReadLine() is { } line)
            {
                consumed += line.Length + 1;
                if (consumed > maxBytes)
                {
                    break;
                }

                if (!line.Contains("\"cwd\"", StringComparison.Ordinal) && !line.Contains("\"user\"", StringComparison.Ordinal))
                {
                    continue;
                }

                using var document = JsonRead.TryParse(line);
                if (document is null || !document.RootElement.IsObject())
                {
                    continue;
                }

                cwd ??= SessionFileParser.CleanPath(document.RootElement.Str("cwd")) is { Length: > 0 } found ? found : null;
                prompt ??= TypedPrompt(document.RootElement);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Unreadable or gone: callers fall back to the newest folder and the title.
        }

        return new TranscriptHead(cwd, prompt);
    }

    /// <summary>
    /// The text of a prompt the user typed: a main-thread user line that is not Claude Code's own
    /// (meta, compaction summary), a tool's result or a command's markup (<c>&lt;command-name&gt;</c>…).
    /// </summary>
    private static string? TypedPrompt(JsonElement entry)
    {
        if (entry.Str("type") != "user" || entry.Bool("isMeta") == true || entry.Bool("isSidechain") == true
            || entry.Bool("isCompactSummary") == true || entry.Obj("message") is not { } message)
        {
            return null;
        }

        var text = message.TryGetProperty("content", out var content) ? content.ValueKind switch
        {
            JsonValueKind.String => content.GetString(),
            JsonValueKind.Array => FirstText(content),
            _ => null,
        } : null;
        text = text?.Trim();
        return string.IsNullOrEmpty(text) || text.StartsWith('<') ? null : Cap(text);
    }

    /// <summary>The first text part of a content array; none when the line carries a tool's result.</summary>
    private static string? FirstText(JsonElement content)
    {
        string? text = null;
        foreach (var part in content.EnumerateArray())
        {
            var type = part.Str("type");
            if (type == "tool_result")
            {
                return null;
            }

            text ??= type == "text" ? part.Str("text") : null;
        }

        return text;
    }

    private static string Cap(string prompt) => prompt.Length > PromptLength ? prompt[..PromptLength] : prompt;

    public static TranscriptFacts FromLines(IReadOnlyList<string> lines)
    {
        var state = new Accumulator();
        for (var i = lines.Count - 1; i >= 0 && !state.Complete; i--)
        {
            using var document = JsonRead.TryParse(lines[i]);
            if (document is not null && document.RootElement.IsObject())
            {
                state.Take(document.RootElement);
            }
        }

        return new TranscriptFacts(state.Used, state.Model, state.Title ?? "", state.Cwd, state.Timestamp, state.Prompt);
    }

    /// <summary>A title without Claude Code's leading status glyph (spinner frame or star).</summary>
    public static string CleanTitle(string? title)
    {
        var text = (title ?? "").Trim();
        while (text.Length > 0 && (StatusGlyphs.Contains(text[0]) || IsBraille(text[0])))
        {
            text = text[1..].TrimStart();
        }

        return SessionFileParser.Cap(text);
    }

    private static bool IsBraille(char c) => c is >= '⠀' and <= '⣿';

    /// <summary>Collects the newest value of each fact while the lines are walked backwards.</summary>
    private sealed class Accumulator
    {
        private bool _hasUsage;

        public long? Used { get; private set; }
        public string? Model { get; private set; }
        public string? Title { get; private set; }
        public string? Prompt { get; private set; }
        public string? Cwd { get; private set; }
        public DateTimeOffset? Timestamp { get; private set; }

        public bool Complete => _hasUsage && Title is not null && Prompt is not null && Cwd is not null && Timestamp is not null;

        public void Take(JsonElement entry)
        {
            var type = entry.Str("type");
            if (!_hasUsage && type == "assistant" && entry.Bool("isSidechain") != true)
            {
                TakeUsage(entry);
            }

            if (Title is null && type == "ai-title" && entry.Str("aiTitle") is { } title)
            {
                Title = CleanTitle(title);
            }

            if (Prompt is null && type == "last-prompt" && entry.Str("lastPrompt") is { } prompt)
            {
                Prompt = Cap(prompt);
            }

            if (Cwd is null && SessionFileParser.CleanPath(entry.Str("cwd")) is { Length: > 0 } cwd)
            {
                Cwd = cwd;
            }

            if (Timestamp is null && DateTimeOffset.TryParse(entry.Str("timestamp"), out var timestamp))
            {
                Timestamp = timestamp;
            }
        }

        private void TakeUsage(JsonElement entry)
        {
            if (entry.Obj("message") is not { } message || message.Obj("usage") is not { } usage)
            {
                return;
            }

            _hasUsage = true;
            Used = ContextMath.UsedTokens(usage);
            var model = message.Str("model");
            Model = model is null ? null : model.Length > 64 ? model[..64] : model;
        }
    }
}
