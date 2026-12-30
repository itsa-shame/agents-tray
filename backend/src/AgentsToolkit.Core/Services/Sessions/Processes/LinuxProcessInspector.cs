using System.Globalization;
using System.Text;

namespace AgentsToolkit.Core.Services.Sessions.Processes;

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
            return EnvironmentBlock.Parse(Encoding.UTF8.GetString(bytes), names, false);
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
        if (end < 0) return null;

        var fields = stat[(end + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length > 1 &&
               int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var parent)
            ? parent
            : null;
    }

    private static string Pid(int pid)
    {
        return pid.ToString(CultureInfo.InvariantCulture);
    }
}