using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>
///     The headless runs among a scan's sessions, so the user sees what works without a terminal and can stop it: the
///     session an agent's own files tell of is marked, and a run they do not tell of gets a row of its own.
/// </summary>
public static class HeadlessSessions
{
    private const int MaxTitle = 80;

    public static SessionsSnapshot In(SessionsSnapshot scan, HeadlessRuns runs)
    {
        var going = runs.Going;
        if (going.Count == 0) return scan;

        var told = new HashSet<string>(StringComparer.Ordinal);
        var sessions = scan.Sessions.Select(session =>
        {
            if (runs.RunOf(session.Pid) is not { } id) return session;

            told.Add(id);
            return session with { Headless = true };
        }).ToList();
        sessions.AddRange(going.Where(run => !told.Contains(run.Run.Id)).Select(Row));
        return scan with { Sessions = sessions };
    }

    private static ActiveSession Row(GoingRun run)
    {
        return new ActiveSession(run.Pid, run.Run.Id, Title(run.Prompt), SessionStatus.Busy, run.Run.Folder,
            run.Run.AccountId, null, null, null, null, run.Run.StartedAt, null) { Agent = run.Run.Agent, Headless = true };
    }

    /// <summary>The prompt's first line, as an agent titles a session by its first message.</summary>
    private static string Title(string prompt)
    {
        var line = prompt.Trim().Split('\n', 2)[0].Trim();
        return line.Length > MaxTitle ? line[..(MaxTitle - 1)] + "…" : line;
    }
}
