using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch.Apps.Models;
using AgentsTray.Domain.Launch.Methods;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>
///     Installs the tray's helper into an IDE: the extension through the VS Code build's own command line (it loads in
///     open windows at once), the plugin's jar copied into the JetBrains IDE's plugins folder (loaded at its next start).
/// </summary>
/// <param name="jetBrainsJar">The plugin's jar this install carries (beside the backend: helpers/agents-tray-launcher.jar).</param>
public sealed class IdeHelperInstaller(
    HostOs os,
    AppPaths paths,
    ICommandRunner runner,
    string jetBrainsJar,
    ILogger<IdeHelperInstaller> logger)
{
    public HelperInstallOutcome Install(FoundApp found)
    {
        try
        {
            return found.App.Kind switch
            {
                LaunchAppKind.VsCode => InstallExtension(found),
                LaunchAppKind.JetBrains => InstallPlugin(found),
                _ => new HelperInstallOutcome(LaunchHelperState.NotNeeded, false, null)
            };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogError(error, "helper: install into {App} failed", found.App.Id);
            return new HelperInstallOutcome(found.App.Helper, false, error.Message);
        }
    }

    private HelperInstallOutcome InstallExtension(FoundApp found)
    {
        var vsix = Path.Combine(paths.IdeDir, $"{IdeHelpers.JetBrainsPluginName}-{IdeHelpers.Version}.vsix");
        VsCodeExtensionPackage.Write(vsix);
        var result = runner.Run(IdeCommands.InstallExtension(os, found, vsix));
        var state = IdeHelpers.VsCodeState(found.HelperFolder!);
        if (result.Succeeded && state == LaunchHelperState.Installed)
        {
            logger.LogInformation("helper: extension {Version} installed into {App}", IdeHelpers.Version, found.App.Id);
            return new HelperInstallOutcome(state, false, null);
        }

        var error = (result.Error.Trim() is { Length: > 0 } text ? text : result.Output.Trim()) is { Length: > 0 } message
            ? message
            : $"exit code {result.ExitCode}";
        logger.LogError("helper: {App} --install-extension: {Error}", found.App.Id, error);
        return new HelperInstallOutcome(state, false, error);
    }

    /// <summary>Copies the jar in through a temp file; a jar the running IDE holds open (Windows) fails until the IDE is closed.</summary>
    private HelperInstallOutcome InstallPlugin(FoundApp found)
    {
        if (!File.Exists(jetBrainsJar))
            throw new IOException($"This install carries no JetBrains plugin: {jetBrainsJar}");

        var target = IdeHelpers.JetBrainsJar(found.HelperFolder!);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temp = target + ".tmp";
        File.Copy(jetBrainsJar, temp, true);
        File.Move(temp, target, true);
        logger.LogInformation("helper: plugin {Version} copied into {Folder}", IdeHelpers.Version, found.HelperFolder);
        return new HelperInstallOutcome(IdeHelpers.JetBrainsState(found.HelperFolder!), true, null);
    }
}
