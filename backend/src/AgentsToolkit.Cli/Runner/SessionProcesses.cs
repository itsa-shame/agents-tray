using AgentsToolkit.Cli.Runner.Unix;

namespace AgentsToolkit.Cli.Runner;

/// <summary>The plain part of a runner's stop: which processes of its session end, in which order.</summary>
internal static class SessionProcesses
{
    /// <summary>
    ///     A Unix session: the runner, the processes of its process group (an orphan keeps its group when its parent ends)
    ///     and every process below one of them (one that left the group, as a tool started in a session of its own does);
    ///     the group an agent leads on the runner's pseudo terminal counts as the runner's, orphans too;
    ///     never one of the runner's ancestors (macOS Terminal's login leads the group of its tab).
    /// </summary>
    public static IReadOnlySet<int> UnixMembers(IReadOnlyList<ProcessRow> rows, int runner)
    {
        var group = rows.FirstOrDefault(row => row.Pid == runner)?.Group ?? runner;
        var ancestors = Ancestors(rows, runner);
        var groups = rows.Where(row => row.Parent == runner && row.Group == row.Pid).Select(row => row.Group)
            .Append(group).ToHashSet();
        var members = rows.Where(row => groups.Contains(row.Group) && !ancestors.Contains(row.Pid))
            .Select(row => row.Pid).ToHashSet();
        members.Add(runner);
        bool grew;
        do
        {
            grew = false;
            foreach (var row in rows)
                if (row.Pid != row.Parent && !ancestors.Contains(row.Pid) && members.Contains(row.Parent) &&
                    members.Add(row.Pid))
                    grew = true;
        } while (grew);

        return members;
    }

    /// <summary>
    ///     Whether the runner's process group is the session's alone: the runner leads it (a Linux terminal runs it in a
    ///     session of its own; a shell with job control gives each command its group), or its parent, macOS Terminal's
    ///     login, does (the tab's shell was replaced by the runner). A group the runner shares with the shell that ran it
    ///     (a script) holds that shell's other commands too.
    /// </summary>
    public static bool OwnsItsGroup(IReadOnlyList<ProcessRow> rows, int runner)
    {
        if (rows.FirstOrDefault(row => row.Pid == runner) is not { } self) return false;
        if (self.Group == runner) return true;

        var parent = rows.FirstOrDefault(row => row.Pid == self.Parent);
        return parent is not null && self.Group == parent.Pid && parent.Group == parent.Pid &&
               Path.GetFileName(parent.Command) == "login";
    }

    private static HashSet<int> Ancestors(IReadOnlyList<ProcessRow> rows, int pid)
    {
        var parents = rows.GroupBy(row => row.Pid).ToDictionary(group => group.Key, group => group.First().Parent);
        var ancestors = new HashSet<int>();
        var current = pid;
        while (parents.TryGetValue(current, out var parent) && parent > 0 && parent != current && ancestors.Add(parent))
            current = parent;

        return ancestors;
    }

    /// <summary>
    ///     <paramref name="spare" /> (the backend, when it was started from a terminal inside the session) and every member
    ///     below it; none when it is no member.
    /// </summary>
    /// <param name="members">The session's processes (the runner's job).</param>
    /// <param name="parentOf">A process's parent, null when it is gone.</param>
    public static IReadOnlySet<int> Spared(IReadOnlyCollection<int> members, int spare, Func<int, int?> parentOf)
    {
        var spared = new HashSet<int>();
        if (!members.Contains(spare)) return spared;

        spared.Add(spare);
        var parents = members.Distinct().ToDictionary(member => member, parentOf);
        bool grew;
        do
        {
            grew = false;
            foreach (var (member, parent) in parents)
                if (parent is { } p && spared.Contains(p) && spared.Add(member))
                    grew = true;
        } while (grew);

        return spared;
    }

    /// <summary>
    ///     The session's process first (once ended it starts no more), then the other members; never the runner itself nor
    ///     a spared one.
    /// </summary>
    public static IReadOnlyList<int> StopOrder(IReadOnlyCollection<int> members, int sessionPid, int runner,
        IReadOnlySet<int> spared)
    {
        var order = new List<int>();
        if (members.Contains(sessionPid) && sessionPid != runner && !spared.Contains(sessionPid)) order.Add(sessionPid);

        order.AddRange(members.Distinct().Where(member => member != runner && member != sessionPid && !spared.Contains(member)));
        return order;
    }
}
