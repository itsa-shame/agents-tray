using AgentsTray.Core.Platform;

namespace AgentsTray.Backend;

/// <summary>
///     How a backend opens: the OS it serves, where the CLI that terminals run lives, and whether it serves made-up data
///     (a screenshot run: nothing read from the machine, nothing saved).
/// </summary>
public sealed record BackendOptions(HostOs Os, string CliPath, bool Demo = false)
{
    /// <summary>
    ///     The IDE plugins this install carries (IdeHelpers.VsCodePackage, IdeHelpers.JetBrainsPackage): plugins/ beside the
    ///     backend; in the macOS bundle Contents/Resources/plugins (the backend runs from Contents/Helpers).
    /// </summary>
    public string IdePlugins { get; init; } = DefaultIdePlugins(AppContext.BaseDirectory);

    /// <summary>A desktop's backend, or a server's (<see cref="BackendMode.Server" />).</summary>
    public BackendMode Mode { get; init; } = BackendMode.Desktop;

    /// <summary>
    ///     Whether OpenSSL can be used (<see cref="OpenSsl" />); false: token protection and downloads refuse instead of
    ///     aborting the process.
    /// </summary>
    public bool HasOpenSsl { get; init; } = true;

    /// <summary>The folder of the backend's lock and channel, where ssh's askpass helper asks; null = the data folder's.</summary>
    public string? InstanceDir { get; init; }

    public static string DefaultIdePlugins(string backendFolder)
    {
        var beside = Path.Combine(backendFolder, "plugins");
        var bundled = Path.GetFullPath(Path.Combine(backendFolder, "..", "Resources", "plugins"));
        return !Directory.Exists(beside) && Directory.Exists(bundled) ? bundled : beside;
    }
}
