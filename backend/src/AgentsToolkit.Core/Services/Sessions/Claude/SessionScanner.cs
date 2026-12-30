using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Core.Services.StatusLine.Records;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Claude;

/// <summary>
///     Lists the running Claude Code sessions of every Claude folder (the main one, each subscription's own) with their
///     transcript and status-line facts; a session belongs to its folder's subscription unless the launch marker or the
///     status line names another (a token subscription runs on the main folder).
/// </summary>
public sealed partial class SessionScanner(
    Func<IReadOnlyList<ClaudeHome>> homes,
    StatusStore statusStore,
    LaunchMarkerStore markers,
    IProcessProbe probe,
    TranscriptCache cache)
{
    public ScanResult Scan()
    {
        try
        {
            var records = statusStore.ReadAll();
            var latestStatus = records
                .GroupBy(record => record.SessionId)
                .ToDictionary(group => group.Key, group => group.MaxBy(record => record.ObservedAt)!);
            var sessions = homes()
                .SelectMany(home => ReadSessionFiles(home).Select(file => (Home: home, File: file)))
                .Where(found => probe.IsAlive(found.File.Pid, found.File.ProcStart, found.File.StartedAt))
                .Select(found => Describe(found.Home, found.File, latestStatus.GetValueOrDefault(found.File.SessionId)))
                .OrderByDescending(session => session.StartedAt)
                .ThenBy(session => session.Pid)
                .ToList();
            return new ScanResult(sessions, records, null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new ScanResult([], [], error.Message);
        }
    }

    private ActiveSession Describe(ClaudeHome home, SessionFile file, StatusRecord? status)
    {
        var transcript = cache.Locate(home.Paths, file.SessionId, file.Cwd);
        var facts = transcript is null ? null : cache.Get(transcript);
        return SessionAssembler.Build(file, facts, status, markers.Read(file.Pid), home.AccountId);
    }

    private static IEnumerable<SessionFile> ReadSessionFiles(ClaudeHome home)
    {
        if (!Directory.Exists(home.Paths.SessionsDir)) return [];

        return Directory.EnumerateFiles(home.Paths.SessionsDir, "*.json")
            .Where(path => SessionFileName().IsMatch(Path.GetFileName(path)))
            .Select(TryRead)
            .OfType<SessionFile>()
            .ToList();
    }

    private static SessionFile? TryRead(string path)
    {
        try
        {
            return SessionFileParser.Parse(SharedFile.ReadAllText(path));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The session ended and removed its file between listing and reading.
            return null;
        }
    }

    [GeneratedRegex(@"\A\d{1,10}\.json\z")]
    private static partial Regex SessionFileName();
}
