namespace AgentsTray.Core.Sessions.Processes;

/// <summary>A process in a snapshot: its id, its parent's id and when it started (null when unreadable).</summary>
public sealed record ProcessNode(int Pid, int? ParentId, DateTime? StartTime);

/// <summary>
///     The processes Stop ends: a session's process and everything it started, taken from one snapshot before anything is
///     ended. .NET's Kill(entireProcessTree) walked the tree while ending it and left a shell command started from
///     Claude's
///     <c>!</c> mode running (powershell, its conhost and ping; KNOWN-ISSUES W4).
/// </summary>
public static class ProcessTree
{
    /// <summary>
    ///     <paramref name="root" /> first (it can start no more once ended), then its descendants in
    ///     <paramref name="processes" />,
    ///     nearest first. A process that names a parent but started before it belongs to an earlier process with a reused id
    ///     and is left out; an unknown start time counts by its parent alone. <paramref name="spare" /> (the tray itself, when
    ///     it
    ///     was started from a terminal inside the session) is never in the list, nor is anything below it.
    /// </summary>
    public static IReadOnlyList<int> KillOrder(int root, IReadOnlyList<ProcessNode> processes, int? spare = null)
    {
        var byParent = processes.Where(node => node.ParentId is not null).ToLookup(node => node.ParentId!.Value);
        var starts = processes.GroupBy(node => node.Pid)
            .ToDictionary(group => group.Key, group => group.First().StartTime);
        var order = new List<int> { root };
        var seen = new HashSet<int> { root };
        var queue = new Queue<int>([root]);
        while (queue.TryDequeue(out var parent))
        {
            var parentStart = starts.GetValueOrDefault(parent);
            foreach (var child in byParent[parent])
                if (child.Pid != spare && !seen.Contains(child.Pid) && !StartedBefore(child.StartTime, parentStart))
                {
                    seen.Add(child.Pid);
                    order.Add(child.Pid);
                    queue.Enqueue(child.Pid);
                }
        }

        return order;
    }

    private static bool StartedBefore(DateTime? child, DateTime? parent)
    {
        return child is { } c && parent is { } p && c < p;
    }
}