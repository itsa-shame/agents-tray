using System.ComponentModel;
using System.Diagnostics;

namespace AgentsToolkit.Core.Services.Sessions.Processes;

internal static class ProcessStart
{
    /// <summary>Whether the process runs, and its start time when it can be read.</summary>
    public static (bool Running, DateTime? Start) Read(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return process.HasExited ? (false, null) : (true, process.StartTime);
        }
        catch (ArgumentException)
        {
            return (false, null);
        }
        catch (InvalidOperationException)
        {
            return (false, null);
        }
        catch (Win32Exception)
        {
            // Access denied (e.g. an elevated process): it exists, its start time is unreadable.
            return (true, null);
        }
        catch (NotSupportedException)
        {
            return (true, null);
        }
    }
}