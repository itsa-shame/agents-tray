using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.Remote.Ssh;

/// <summary>
///     The system's OpenSSH programs (docs/remote-agents/PLAN.md, decision 6): Windows' own in System32\OpenSSH, the
///     distribution's or Apple's in /usr/bin, else the first on PATH. The tray brings no ssh of its own.
/// </summary>
public static class SshExecutable
{
    public const string Ssh = "ssh";

    /// <summary>The program's full path; null when this computer has none.</summary>
    public static string? Find(string program)
    {
        var found = Find(program, Host.Current, Environment.GetEnvironmentVariable("SystemRoot"),
            Environment.GetEnvironmentVariable("PATH"), path => File.Exists(Machine.Current.Program(path)));
        return found is null ? null : Machine.Current.Program(found);
    }

    /// <param name="program"><see cref="Ssh" />, or another OpenSSH program (ssh-keygen).</param>
    /// <param name="os">The OS whose places are looked at.</param>
    /// <param name="systemRoot">Windows' folder (<c>%SystemRoot%</c>).</param>
    /// <param name="pathVariable">PATH.</param>
    /// <param name="exists">Whether a file exists.</param>
    public static string? Find(string program, HostOs os, string? systemRoot, string? pathVariable,
        Func<string, bool> exists)
    {
        var windows = os == HostOs.Windows;
        var name = windows ? program + ".exe" : program;
        var separator = windows ? '\\' : '/';
        IEnumerable<string> system = windows
            ? systemRoot is { Length: > 0 } ? [Join(systemRoot, $@"System32\OpenSSH\{name}", separator)] : []
            : [$"/usr/bin/{name}"];
        var onPath = (pathVariable ?? "")
            .Split(Host.PathListSeparator(os), StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(folder => Host.IsFullPath(os, folder))
            .Select(folder => Join(folder, name, separator));
        return system.Concat(onPath).FirstOrDefault(exists);
    }

    private static string Join(string folder, string name, char separator)
    {
        return folder.TrimEnd('\\', '/') + separator + name;
    }
}
