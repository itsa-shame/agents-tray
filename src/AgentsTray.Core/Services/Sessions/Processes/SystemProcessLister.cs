using System.ComponentModel;
using System.Diagnostics;
using AgentsTray.Core.Services.Sessions.Models;

namespace AgentsTray.Core.Services.Sessions.Processes;

public sealed class SystemProcessLister(IProcessInspector inspector) : IProcessLister
{
    public IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names)
    {
        return List(names, []);
    }

    public IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names, IReadOnlyCollection<string> variables)
    {
        var result = new List<AgentProcess>();
        foreach (var name in names)
        foreach (var process in Process.GetProcessesByName(name))
            using (process)
            {
                result.Add(new AgentProcess(process.Id, StartOf(process),
                    Normalize(inspector.WorkingDirectory(process.Id)), inspector.Arguments(process.Id))
                {
                    Variables = variables.Count == 0 ? null : inspector.Variables(process.Id, variables)
                });
            }

        return result;
    }

    /// <summary>Without the trailing separator Windows keeps on the current directory ("D:\x\" → "D:\x").</summary>
    internal static string? Normalize(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        var trimmed = path.TrimEnd('\\', '/');
        return trimmed.Length == 0 || trimmed.EndsWith(':') ? path : trimmed;
    }

    private static DateTime? StartOf(Process process)
    {
        try
        {
            return process.StartTime;
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            return null;
        }
    }
}