using System.Diagnostics;

namespace AgentsToolkit.Core.Services.Sessions.Processes;

/// <summary>Finds the agent process that runs a helper (a status-line command) by walking up its parents.</summary>
public static class ProcessAncestry
{
    private const int MaxDepth = 8;

    /// <param name="startPid">The helper's own pid.</param>
    /// <param name="lookup">The parent pid and the name of a process, or nulls when it is gone.</param>
    /// <param name="agentNames">Process names of the agent, compared without ".exe" and case.</param>
    public static int? FindAgent(int startPid, Func<int, (int? Parent, string? Name)> lookup,
        IReadOnlyCollection<string> agentNames)
    {
        var pid = startPid;
        for (var depth = 0; depth < MaxDepth; depth++)
        {
            var parent = lookup(pid).Parent;
            if (parent is not > 0 || parent == pid) return null;

            var name = lookup(parent.Value).Name;
            if (name is not null && agentNames.Contains(BareName(name), StringComparer.OrdinalIgnoreCase))
                return parent;

            pid = parent.Value;
        }

        return null;
    }

    public static int? FindAgentOfCurrentProcess(IProcessInspector inspector, IReadOnlyCollection<string> agentNames)
    {
        return FindAgent(Environment.ProcessId, pid => (inspector.ParentId(pid), NameOf(pid)), agentNames);
    }

    internal static string BareName(string name)
    {
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
    }

    private static string? NameOf(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return process.ProcessName;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }
}