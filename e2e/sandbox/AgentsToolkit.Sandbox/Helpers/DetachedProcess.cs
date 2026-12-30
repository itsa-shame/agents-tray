using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace AgentsToolkit.Sandbox.Helpers;

/// <summary>
///     Starts a process that belongs to a fake server rather than to whoever started it (a tmux session outlives the ssh
///     that made it, as on a real server): no standard streams of the caller; on Windows out of the caller's job
///     (<c>CREATE_BREAKAWAY_FROM_JOB</c>: the local runner's job allows it, and its stop must not reach the server's
///     sessions), on Linux in a session of its own (<c>setsid</c>), on macOS in a process group of its own (perl's
///     <c>setpgrp</c>), so the runner's process group stop does not reach it either.
/// </summary>
public static class DetachedProcess
{
    private const string Setsid = "/usr/bin/setsid";
    private const string Perl = "/usr/bin/perl";
    private const string PerlGroupLeader = "setpgrp(0, 0); exec { $ARGV[0] } @ARGV or die \"exec $ARGV[0]: $!\\n\";";
    private const uint NoWindow = 0x08000000;
    private const uint Unicode = 0x00000400;
    private const uint Breakaway = 0x01000000;
    private const uint NewGroup = 0x00000200;

    /// <summary>The new process's id.</summary>
    /// <exception cref="Win32Exception">It did not start.</exception>
    public static int Start(string file, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string?> environment,
        string folder)
    {
        return OperatingSystem.IsWindows()
            ? StartWindows(file, arguments, environment, folder)
            : StartUnix(file, arguments, environment, folder);
    }

    private static int StartUnix(string file, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string?> environment,
        string folder)
    {
        var (program, line) = OperatingSystem.IsLinux() && File.Exists(Setsid) ? (Setsid, (string[])[file, .. arguments])
            : OperatingSystem.IsMacOS() && File.Exists(Perl) ? (Perl, ["-e", PerlGroupLeader, file, .. arguments])
            : (file, arguments.ToArray());
        var info = new ProcessStartInfo(program)
        {
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, WorkingDirectory = folder
        };
        foreach (var argument in line) info.ArgumentList.Add(argument);
        Apply(info, environment);
        using var process = Process.Start(info) ?? throw new Win32Exception($"{file} did not start.");
        process.StandardInput.Close();
        return process.Id;
    }

    private static void Apply(ProcessStartInfo info, IReadOnlyDictionary<string, string?> environment)
    {
        info.Environment.Clear();
        foreach (var (name, value) in environment)
            if (value is not null)
                info.Environment[name] = value;
    }

    [SupportedOSPlatform("windows")]
    private static int StartWindows(string file, IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string?> environment, string folder)
    {
        var commandLine = new StringBuilder(Quote(file));
        foreach (var argument in arguments) commandLine.Append(' ').Append(Quote(argument));
        var block = EnvironmentBlock(environment);
        var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>() };
        foreach (var flags in new[] { NoWindow | Unicode | Breakaway | NewGroup, NoWindow | Unicode | NewGroup })
        {
            if (CreateProcessW(null, new StringBuilder(commandLine.ToString()), IntPtr.Zero, IntPtr.Zero, false, flags, block,
                    folder, ref startup, out var created))
            {
                CloseHandle(created.Thread);
                CloseHandle(created.Process);
                return created.ProcessId;
            }

            // Access denied: a job that allows no breakaway; started inside it then.
            if (Marshal.GetLastPInvokeError() != 5) break;
        }

        throw new Win32Exception(Marshal.GetLastPInvokeError(), $"{file} did not start.");
    }

    /// <summary>A Windows command line's argument, quoted as CommandLineToArgvW reads it back.</summary>
    public static string Quote(string argument)
    {
        if (argument.Length > 0 && argument.IndexOfAny([' ', '\t', '"']) < 0) return argument;

        var quoted = new StringBuilder("\"");
        var slashes = 0;
        foreach (var c in argument)
        {
            if (c == '\\')
            {
                slashes++;
                continue;
            }

            quoted.Append('\\', c == '"' ? slashes * 2 + 1 : slashes).Append(c);
            slashes = 0;
        }

        return quoted.Append('\\', slashes * 2).Append('"').ToString();
    }

    private static string EnvironmentBlock(IReadOnlyDictionary<string, string?> environment)
    {
        var block = new StringBuilder();
        foreach (var (name, value) in environment.Where(pair => pair.Value is not null)
                     .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
            block.Append(name).Append('=').Append(value).Append('\0');
        return block.Append('\0').ToString();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        public int Size;
        public string? Reserved, Desktop, Title;
        public int X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        public short ShowWindow, Reserved2;
        public IntPtr Reserved3, StdInput, StdOutput, StdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public IntPtr Process, Thread;
        public int ProcessId, ThreadId;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CreateProcessW(string? application, StringBuilder commandLine, IntPtr processAttributes,
        IntPtr threadAttributes, bool inheritHandles, uint flags, string environment, string folder,
        ref StartupInfo startup, out ProcessInformation information);
}
