using AgentsTray.Core.Platform;

namespace AgentsTray.Backend;

/// <summary>
///     How a backend opens: the OS it serves, where the CLI that terminals run lives, and whether it serves made-up data
///     (a screenshot run: nothing read from the machine, nothing saved).
/// </summary>
public sealed record BackendOptions(HostOs Os, string CliPath, bool Demo = false)
{
    /// <summary>
    ///     The JetBrains plugin this install carries: helpers/agents-tray-launcher.jar beside the backend; in the macOS
    ///     bundle Contents/Resources/helpers (the backend runs from Contents/Helpers).
    /// </summary>
    public string JetBrainsPlugin { get; init; } = DefaultJetBrainsPlugin(AppContext.BaseDirectory);

    public static string DefaultJetBrainsPlugin(string backendFolder)
    {
        const string jar = "agents-tray-launcher.jar";
        var beside = Path.Combine(backendFolder, "helpers", jar);
        var bundled = Path.GetFullPath(Path.Combine(backendFolder, "..", "Resources", "helpers", jar));
        return !File.Exists(beside) && File.Exists(bundled) ? bundled : beside;
    }
}
