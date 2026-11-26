using System.Diagnostics;
using AgentsTray.Core.Platform;

namespace AgentsTray.Core.Sessions.Processes;

/// <summary>
/// What .NET does not tell about another process of the same user: its working folder, its
/// arguments and its parent. Every answer is null when the process is gone or not readable.
/// </summary>
public interface IProcessInspector
{
    string? WorkingDirectory(int pid);

    /// <summary>The arguments after the program itself (argv[1..]).</summary>
    IReadOnlyList<string>? Arguments(int pid);

    int? ParentId(int pid);
}

public static class ProcessInspectors
{
    public static IProcessInspector For(HostOs os) => os switch
    {
        HostOs.Windows => new WindowsProcessInspector(),
        HostOs.MacOS => new MacProcessInspector(),
        _ => new LinuxProcessInspector(),
    };
}

/// <summary>A running process of an agent, as the scanners see it.</summary>
public sealed record AgentProcess(int Pid, DateTime? StartTime, string? Cwd, IReadOnlyList<string>? Arguments);

/// <summary>Lists the running processes with one of the given names (without .exe).</summary>
public interface IProcessLister
{
    IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names);
}

public sealed class SystemProcessLister(IProcessInspector inspector) : IProcessLister
{
    public IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names)
    {
        var result = new List<AgentProcess>();
        foreach (var name in names)
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    result.Add(new AgentProcess(process.Id, StartOf(process), Normalize(inspector.WorkingDirectory(process.Id)), inspector.Arguments(process.Id)));
                }
            }
        }

        return result;
    }

    /// <summary>Without the trailing separator Windows keeps on the current directory ("D:\x\" → "D:\x").</summary>
    internal static string? Normalize(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        var trimmed = path.TrimEnd('\\', '/');
        return trimmed.Length == 0 || trimmed.EndsWith(':') ? path : trimmed;
    }

    private static DateTime? StartOf(Process process)
    {
        try
        {
            return process.StartTime;
        }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return null;
        }
    }
}

/// <summary>Finds the agent process that runs a helper (a status-line command) by walking up its parents.</summary>
public static class ProcessAncestry
{
    private const int MaxDepth = 8;

    /// <param name="startPid">The helper's own pid.</param>
    /// <param name="lookup">The parent pid and the name of a process, or nulls when it is gone.</param>
    /// <param name="agentNames">Process names of the agent, compared without ".exe" and case.</param>
    public static int? FindAgent(int startPid, Func<int, (int? Parent, string? Name)> lookup, IReadOnlyCollection<string> agentNames)
    {
        var pid = startPid;
        for (var depth = 0; depth < MaxDepth; depth++)
        {
            var parent = lookup(pid).Parent;
            if (parent is not (> 0) || parent == pid)
            {
                return null;
            }

            var name = lookup(parent.Value).Name;
            if (name is not null && agentNames.Contains(BareName(name), StringComparer.OrdinalIgnoreCase))
            {
                return parent;
            }

            pid = parent.Value;
        }

        return null;
    }

    public static int? FindAgentOfCurrentProcess(IProcessInspector inspector, IReadOnlyCollection<string> agentNames) =>
        FindAgent(Environment.ProcessId, pid => (inspector.ParentId(pid), NameOf(pid)), agentNames);

    internal static string BareName(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;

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
