using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace AgentsTray.Core.Sessions.Processes;

/// <summary>Linux: /proc/&lt;pid&gt;/cwd, /proc/&lt;pid&gt;/cmdline and /proc/&lt;pid&gt;/stat.</summary>
public sealed class LinuxProcessInspector(string procRoot = "/proc") : IProcessInspector
{
    public string? WorkingDirectory(int pid)
    {
        try
        {
            return new FileInfo(Path.Combine(procRoot, Pid(pid), "cwd")).LinkTarget;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public IReadOnlyList<string>? Arguments(int pid)
    {
        try
        {
            var bytes = File.ReadAllBytes(Path.Combine(procRoot, Pid(pid), "cmdline"));
            var parts = Encoding.UTF8.GetString(bytes).Split('\0');
            // The buffer ends with a NUL, which leaves an empty last part.
            var count = parts.Length > 0 && parts[^1].Length == 0 ? parts.Length - 1 : parts.Length;
            return count == 0 ? null : parts[1..count];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public int? ParentId(int pid)
    {
        try
        {
            return ParseParent(File.ReadAllText(Path.Combine(procRoot, Pid(pid), "stat")));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public IReadOnlyDictionary<string, string>? Variables(int pid, IReadOnlyCollection<string> names)
    {
        try
        {
            var bytes = File.ReadAllBytes(Path.Combine(procRoot, Pid(pid), "environ"));
            return EnvironmentBlock.Parse(Encoding.UTF8.GetString(bytes), names, ignoreCase: false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>"1234 (name with spaces) S 1200 …": the fourth field, counted after the last ')'.</summary>
    internal static int? ParseParent(string stat)
    {
        var end = stat.LastIndexOf(')');
        if (end < 0)
        {
            return null;
        }

        var fields = stat[(end + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length > 1 && int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var parent) ? parent : null;
    }

    private static string Pid(int pid) => pid.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// macOS: libproc's proc_pidinfo for the working folder (PROC_PIDVNODEPATHINFO) and the parent
/// (PROC_PIDTBSDINFO), sysctl KERN_PROCARGS2 for the arguments. Works on the user's own processes
/// without extra entitlements; the app is not sandboxed.
/// </summary>
public sealed class MacProcessInspector : IProcessInspector
{
    private const string LibSystem = "/usr/lib/libSystem.dylib";
    private const int ProcPidTbsdInfo = 3;
    private const int ProcPidTbsdInfoSize = 136;
    private const int ParentOffset = 16;
    private const int ProcPidVnodePathInfo = 9;
    private const int VnodeInfoSize = 152;
    private const int MaxPathLength = 1024;
    private const int VnodePathInfoSize = 2 * (VnodeInfoSize + MaxPathLength);
    private const int CtlKern = 1;
    private const int KernProcArgs2 = 49;
    private const int MaxArgumentBytes = 256 * 1024;

    public string? WorkingDirectory(int pid)
    {
        var buffer = new byte[VnodePathInfoSize];
        if (!TryPidInfo(pid, ProcPidVnodePathInfo, buffer))
        {
            return null;
        }

        var path = buffer.AsSpan(VnodeInfoSize, MaxPathLength);
        var end = path.IndexOf((byte)0);
        var text = Encoding.UTF8.GetString(end < 0 ? path : path[..end]);
        return text.Length > 0 ? text : null;
    }

    public IReadOnlyList<string>? Arguments(int pid) => ProcArgs(pid) is { } data ? ParseProcArgs(data) : null;

    public IReadOnlyDictionary<string, string>? Variables(int pid, IReadOnlyCollection<string> names) =>
        ProcArgs(pid) is { } data ? ParseProcArgsEnvironment(data, names) : null;

    private static byte[]? ProcArgs(int pid)
    {
        try
        {
            var size = (nuint)MaxArgumentBytes;
            var buffer = new byte[MaxArgumentBytes];
            int[] name = [CtlKern, KernProcArgs2, pid];
            return Sysctl(name, (uint)name.Length, buffer, ref size, IntPtr.Zero, 0) == 0
                ? buffer[..(int)Math.Min(size, (nuint)MaxArgumentBytes)]
                : null;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    public int? ParentId(int pid)
    {
        var buffer = new byte[ProcPidTbsdInfoSize];
        if (!TryPidInfo(pid, ProcPidTbsdInfo, buffer))
        {
            return null;
        }

        var parent = BitConverter.ToUInt32(buffer, ParentOffset);
        return parent is > 0 and <= int.MaxValue ? (int)parent : null;
    }

    /// <summary>KERN_PROCARGS2: int argc, the executable path, NUL padding, then argc NUL-terminated arguments.</summary>
    internal static IReadOnlyList<string>? ParseProcArgs(ReadOnlySpan<byte> data) =>
        SplitProcArgs(data) is { Arguments.Count: > 0 } parts ? parts.Arguments.Skip(1).ToList() : null;

    /// <summary>The environment strings follow the arguments, up to an empty one (Apple's own strings come after it).</summary>
    internal static IReadOnlyDictionary<string, string>? ParseProcArgsEnvironment(ReadOnlySpan<byte> data, IReadOnlyCollection<string> names) =>
        SplitProcArgs(data) is { } parts ? EnvironmentBlock.Parse(parts.Environment, names, ignoreCase: false) : null;

    private static (List<string> Arguments, string Environment)? SplitProcArgs(ReadOnlySpan<byte> data)
    {
        if (data.Length < sizeof(int))
        {
            return null;
        }

        var argc = BitConverter.ToInt32(data[..sizeof(int)]);
        var position = sizeof(int);
        while (position < data.Length && data[position] != 0)
        {
            position++;
        }

        while (position < data.Length && data[position] == 0)
        {
            position++;
        }

        var arguments = new List<string>();
        for (var i = 0; i < argc && position < data.Length; i++)
        {
            var end = data[position..].IndexOf((byte)0);
            var length = end < 0 ? data.Length - position : end;
            arguments.Add(Encoding.UTF8.GetString(data.Slice(position, length)));
            position += length + 1;
        }

        var environment = position < data.Length ? Encoding.UTF8.GetString(data[position..]) : "";
        return (arguments, environment);
    }

    private static bool TryPidInfo(int pid, int flavor, byte[] buffer)
    {
        try
        {
            return ProcPidInfo(pid, flavor, 0, buffer, buffer.Length) == buffer.Length;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    [DllImport(LibSystem, EntryPoint = "proc_pidinfo")]
    private static extern int ProcPidInfo(int pid, int flavor, ulong arg, byte[] buffer, int bufferSize);

    [DllImport(LibSystem, EntryPoint = "sysctl")]
    private static extern int Sysctl(int[] name, uint nameLength, byte[] oldValue, ref nuint oldLength, IntPtr newValue, nuint newLength);
}
