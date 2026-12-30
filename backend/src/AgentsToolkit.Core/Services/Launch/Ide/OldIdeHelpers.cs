namespace AgentsToolkit.Core.Services.Launch.Ide;

/// <summary>
///     The helpers under the names they had until 0.13.0, when the app was Agents Tray: still found (as outdated, so the
///     page offers the update) and taken out once the new one is in, or both would answer.
/// </summary>
internal static class OldIdeHelpers
{
    public const string VsCodeExtensionId = "agentstray.agents-tray-launcher";

    private const string Name = "agents-tray-launcher";

    public static string JetBrainsPluginFolder(string pluginsFolder)
    {
        return Path.Combine(pluginsFolder, Name);
    }

    /// <summary>The old plugin's folder for the new one's <c>&lt;data&gt;/site/pack/agents-toolkit/start/&lt;name&gt;</c>.</summary>
    public static string NeovimPluginFolder(string pluginFolder)
    {
        return Path.Combine(Site(pluginFolder), "pack", "agents-tray", "start", Name);
    }

    public static string NeovimLoaderPath(string pluginFolder)
    {
        return Path.Combine(Site(pluginFolder), "plugin", Name + ".lua");
    }

    private static string Site(string pluginFolder)
    {
        return Path.GetFullPath(Path.Combine(pluginFolder, "..", "..", "..", ".."));
    }
}
