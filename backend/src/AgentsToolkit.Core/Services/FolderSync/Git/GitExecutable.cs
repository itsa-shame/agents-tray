using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>The system's git: the first on PATH (Git for Windows puts its <c>cmd</c> folder there), else its usual places.</summary>
public static class GitExecutable
{
    /// <summary>Its full path; null when this computer has no git.</summary>
    public static string? Find()
    {
        var windows = Host.Current == HostOs.Windows;
        var name = windows ? "git.exe" : "git";
        var onPath = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Host.PathListSeparator(Host.Current), StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(folder => Host.IsFullPath(Host.Current, folder))
            .Select(folder => Path.Combine(folder, name));
        IEnumerable<string> usual = windows
            ? [Path.Combine(Machine.Current.ProgramFiles, "Git", "cmd", name)]
            : ["/usr/bin/git", "/opt/homebrew/bin/git", "/usr/local/bin/git"];
        return onPath.Concat(usual).Select(Machine.Current.Program).FirstOrDefault(File.Exists);
    }
}
