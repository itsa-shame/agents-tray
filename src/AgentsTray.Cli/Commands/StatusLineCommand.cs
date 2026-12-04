using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Sessions.Antigravity;
using AgentsTray.Core.Sessions.Processes;
using AgentsTray.Core.Usage;
using AgentsTray.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Commands;

/// <summary>
///     Claude Code runs this after every reply, the Antigravity CLI on every change of the agent's
///     state, with the session's state as JSON on stdin. It saves the context, state and limits for the
///     tray and prints nothing, so the status line stays empty. With valid arguments it always exits 0:
///     a failure here must never disturb the session.
/// </summary>
internal sealed class StatusLineCommand(AppPaths paths) : Command
{
    public override string Name => "statusline";

    public override string Usage =>
        """
        statusline [--agent claude|antigravity]
            The status-line command of Claude Code (default) or of the Antigravity CLI: saves the session's context,
            state and rate limits for the tray; prints nothing.
        """;

    public override CommandWindow Window => CommandWindow.None;

    protected override IReadOnlyCollection<string> Options => ["--agent"];

    private const int MaxInputBytes = 1 << 20;

    private static readonly AgentKind[] Agents = [AgentKind.Claude, AgentKind.Antigravity];

    protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
    {
        var input = Console.OpenStandardInput();
        if (arguments.Agent(AgentKind.Claude, Agents) == AgentKind.Antigravity)
            SaveAntigravity(input, logger);
        else
            SaveClaude(input, logger);

        return Task.FromResult(ExitCodes.Ok);
    }

    internal void SaveClaude(Stream input, ILogger logger)
    {
        try
        {
            var json = ReadLimited(input);
            var account =
                StatusLineParser.AccountFromEnvironment(
                    Environment.GetEnvironmentVariable(ClaudeCommand.AccountVariable));
            var record = StatusLineParser.Parse(json, account, DateTimeOffset.UtcNow);
            if (record is null)
            {
                logger.LogError(
                    "The Claude Code status-line input ({Length} chars) is not JSON or has no usable session_id",
                    json.Length);
                return;
            }

            new StatusStore(paths.StatusDir).Write(record);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogError(error, "Could not save the Claude Code status-line record");
        }
    }

    /// <summary>
    ///     Antigravity: the record also carries the agent process (the first agy ancestor of this
    ///     helper, which the CLI starts through cmd /c or sh -c), so the tray can tell when the session
    ///     ends and bring its window forward, and the folder it runs on (its --gemini_dir), which tells the
    ///     subscription.
    /// </summary>
    internal void SaveAntigravity(Stream input, ILogger logger)
    {
        try
        {
            var json = ReadLimited(input);
            var inspector = ProcessInspectors.For(Host.Current);
            var pid = ProcessAncestry.FindAgentOfCurrentProcess(inspector,
                AgentProcessFilter.ProcessNames(AgentKind.Antigravity));
            var (procStart, startedAt) = pid is { } agent ? StartOf(agent) : (null, null);
            var geminiDir = pid is { } owner ? AgentProcessFilter.AgyGeminiDir(inspector.Arguments(owner)) : null;
            var record = AgyStatusParser.Parse(json, DateTimeOffset.UtcNow, pid, procStart, startedAt, geminiDir);
            if (record is null)
            {
                logger.LogError(
                    "The Antigravity status-line input ({Length} chars) is not JSON or has no conversation, process or folder",
                    json.Length);
                return;
            }

            new AgyStatusStore(paths.AntigravityDir).Write(record);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
                                          or InvalidOperationException)
        {
            logger.LogError(error, "Could not save the Antigravity status-line record");
        }
    }

    /// <summary>The agent's start: a FILETIME on Windows (what the process probe compares), the time everywhere.</summary>
    private static (long? ProcStart, DateTimeOffset? StartedAt) StartOf(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            var start = process.StartTime;
            return (Host.Current == HostOs.Windows ? start.ToFileTimeUtc() : null,
                new DateTimeOffset(start.ToUniversalTime(), TimeSpan.Zero));
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or Win32Exception
                                          or NotSupportedException)
        {
            return (null, null);
        }
    }

    private static string ReadLimited(Stream input)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = input.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + read > MaxInputBytes)
                throw new ArgumentException("The status-line input is larger than 1 MB.");

            buffer.Write(chunk, 0, read);
        }

        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }
}