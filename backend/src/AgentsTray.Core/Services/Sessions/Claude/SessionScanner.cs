using System.Text.RegularExpressions;
using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Sessions.Helpers;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Core.Services.Sessions.Processes;
using AgentsTray.Core.Services.StatusLine.Models;
using AgentsTray.Core.Services.StatusLine.Records;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Core.Services.Sessions.Claude;

/// <summary>Lists the running Claude Code sessions with their transcript and status-line facts.</summary>
public sealed partial class SessionScanner(
    ClaudePaths claude,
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
            var sessions = ReadSessionFiles()
                .Where(file => probe.IsAlive(file.Pid, file.ProcStart, file.StartedAt))
                .Select(file => Describe(file, latestStatus.GetValueOrDefault(file.SessionId)))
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

    private ActiveSession Describe(SessionFile file, StatusRecord? status)
    {
        var transcript = cache.Locate(claude, file.SessionId, file.Cwd);
        var facts = transcript is null ? null : cache.Get(transcript);
        return SessionAssembler.Build(file, facts, status, markers.Read(file.Pid));
    }

    private IEnumerable<SessionFile> ReadSessionFiles()
    {
        if (!Directory.Exists(claude.SessionsDir)) return [];

        return Directory.EnumerateFiles(claude.SessionsDir, "*.json")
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