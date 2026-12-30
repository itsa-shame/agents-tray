using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.StatusLine.Abstractions;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Core.Services.StatusLine.Records;

namespace AgentsToolkit.Core.Services.Agents.Antigravity;

/// <summary>
///     The Antigravity CLI's status line: run on every change of the agent's state. The record also carries the agent
///     process (the first agy ancestor of the CLI, which agy starts through cmd /c or sh -c), so the tray can tell when
///     the session ends and bring its window forward, and the folder it runs on (its --gemini_dir), which tells the
///     subscription.
/// </summary>
public sealed class AgyStatusLine(AntigravityPaths paths) : IAgentStatusLine
{
    public string Name => "Antigravity";

    public string Unusable => "has no conversation, process or folder";

    public StatusLineFile FileFor(TrayCli cli)
    {
        return StatusLineFile.Antigravity(paths.SettingsFile, cli.Os, cli.Path);
    }

    public bool Save(string json, AppPaths app)
    {
        var inspector = ProcessInspectors.For(Host.Current);
        var pid = ProcessAncestry.FindAgentOfCurrentProcess(inspector, AgyCommandLine.ProcessNames);
        var (procStart, startedAt) = pid is { } agent ? StartOf(agent) : (null, null);
        var geminiDir = pid is { } owner ? AgyCommandLine.GeminiDir(inspector.Arguments(owner)) : null;
        if (AgyStatusParser.Parse(json, DateTimeOffset.UtcNow, pid, procStart, startedAt, geminiDir) is not { } record)
            return false;

        new AgyStatusStore(app.AntigravityDir).Write(record);
        return true;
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
}