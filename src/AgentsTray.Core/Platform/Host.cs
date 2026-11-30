namespace AgentsTray.Core.Platform;

public enum HostOs
{
    Windows,
    MacOS,
    Linux
}

/// <summary>The operating system the app or the CLI runs on, and the user's home folder there.</summary>
public static class Host
{
    public static HostOs Current { get; } = Detect();

    /// <summary>Mac Catalyst counts as macOS: the tray app runs as Catalyst, the CLI as plain macOS.</summary>
    public static HostOs Detect()
    {
        return OperatingSystem.IsWindows() ? HostOs.Windows
            : OperatingSystem.IsMacOS() || OperatingSystem.IsMacCatalyst() ? HostOs.MacOS
            : HostOs.Linux;
    }

    /// <summary>
    ///     The user's home folder. On macOS and Linux it is HOME: the special folders of a Mac Catalyst
    ///     app can point into an app container, while the CLI and Claude Code use the real home.
    /// </summary>
    public static string HomeDirectory()
    {
        return HomeDirectory(Current, Environment.GetEnvironmentVariable("HOME"),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    }

    public static string HomeDirectory(HostOs os, string? homeVariable, string userProfile)
    {
        return os != HostOs.Windows && !string.IsNullOrWhiteSpace(homeVariable) && Path.IsPathRooted(homeVariable)
            ? homeVariable
            : userProfile;
    }

    /// <summary>The separator of the PATH variable.</summary>
    public static char PathListSeparator(HostOs os)
    {
        return os == HostOs.Windows ? ';' : ':';
    }

    /// <summary>
    ///     A full path by the rules of <paramref name="os" /> (not of the machine running the check):
    ///     "D:\x" or "\\server\share" on Windows, "/x" elsewhere.
    /// </summary>
    public static bool IsFullPath(HostOs os, string path)
    {
        return os == HostOs.Windows
            ? path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] is '\\' or '/'
              || path.StartsWith(@"\\", StringComparison.Ordinal) && path.Length > 2
            : path.StartsWith('/');
    }
}