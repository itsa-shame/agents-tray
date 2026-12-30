using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     The processes this test process started itself, by name: the backend runs in this process, so a step's ssh is a
///     child of it. A test kills those to cut a step's session from the local side, never another process's ssh.
/// </summary>
internal static class ChildProcesses
{
    /// <summary>This process's children named <paramref name="name" /> (without <c>.exe</c>).</summary>
    public static IReadOnlyList<Process> Named(string name)
    {
        var self = Environment.ProcessId;
        var children = new List<Process>();
        foreach (var process in Process.GetProcessesByName(name))
            if (ParentOf(process) == self) children.Add(process);
            else process.Dispose();

        return children;
    }

    private static int? ParentOf(Process process)
    {
        try
        {
            return OperatingSystem.IsWindows() ? WindowsParent(process) : UnixParent(process.Id);
        }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception
                                          or IOException or UnauthorizedAccessException)
        {
            // Gone, or not ours to look at.
            return null;
        }
    }

    private static int? WindowsParent(Process process)
    {
        var information = new ProcessBasicInformation();
        var status = NtQueryInformationProcess(process.Handle, 0, ref information, Marshal.SizeOf(information), out _);
        return status == 0 ? (int)information.InheritedFromUniqueProcessId : null;
    }

    /// <summary>The parent from <c>/proc/&lt;pid&gt;/stat</c> (Linux) or <c>ps</c> (macOS).</summary>
    private static int? UnixParent(int pid)
    {
        var stat = $"/proc/{pid}/stat";
        if (File.Exists(stat))
        {
            var text = File.ReadAllText(stat);
            var fields = text[(text.LastIndexOf(')') + 2)..].Split(' ');
            return int.Parse(fields[1], CultureInfo.InvariantCulture);
        }

        using var ps = Process.Start(new ProcessStartInfo("ps", $"-o ppid= -p {pid}")
            { RedirectStandardOutput = true, UseShellExecute = false })!;
        var output = ps.StandardOutput.ReadToEnd().Trim();
        ps.WaitForExit();
        return int.TryParse(output, NumberStyles.None, CultureInfo.InvariantCulture, out var parent) ? parent : null;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(IntPtr process, int informationClass,
        ref ProcessBasicInformation information, int length, out int returned);

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessBasicInformation
    {
        public IntPtr ExitStatus;
        public IntPtr PebBaseAddress;
        public IntPtr AffinityMask;
        public IntPtr BasePriority;
        public IntPtr UniqueProcessId;
        public IntPtr InheritedFromUniqueProcessId;
    }
}
