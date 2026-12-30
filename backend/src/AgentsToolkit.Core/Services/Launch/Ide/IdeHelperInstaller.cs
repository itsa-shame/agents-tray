using System.IO.Compression;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Domain.Launch.Methods;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Launch.Ide;

/// <summary>
///     Installs the tray's plugin into an IDE, from the packages this install carries (built by plugins/vscode and
///     plugins/jetbrains): the .vsix through the VS Code build's own command line (it loads in open windows at once), the
///     JetBrains ZIP unpacked into the IDE's plugins folder (loaded at its next start).
/// </summary>
/// <param name="packages">The folder of the packages: plugins/ beside the backend (BackendOptions.IdePlugins).</param>
public sealed class IdeHelperInstaller(
    HostOs os,
    ICommandRunner runner,
    string packages,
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
                LaunchAppKind.Neovim => InstallNeovimPlugin(found),
                _ => new HelperInstallOutcome(LaunchHelperState.NotNeeded, false, null)
            };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
                                          or InvalidDataException)
        {
            logger.LogError(error, "helper: install into {App} failed", found.App.Id);
            return new HelperInstallOutcome(found.App.Helper, false, error.Message);
        }
    }

    private HelperInstallOutcome InstallExtension(FoundApp found)
    {
        var vsix = Package(IdeHelpers.VsCodePackage);
        var result = runner.Run(IdeCommands.InstallExtension(os, found, vsix));
        var state = IdeHelpers.VsCodeState(found.HelperFolder!);
        if (result.Succeeded && state == LaunchHelperState.Installed)
        {
            logger.LogInformation("helper: extension {Version} installed into {App}", IdeHelpers.Version, found.App.Id);
            if (IdeHelpers.HasOldExtension(found.HelperFolder!) &&
                !runner.Run(IdeCommands.UninstallExtension(os, found, OldIdeHelpers.VsCodeExtensionId)).Succeeded)
                logger.LogWarning("helper: the old extension {Id} stays in {App}", OldIdeHelpers.VsCodeExtensionId, found.App.Id);
            return new HelperInstallOutcome(state, false, null);
        }

        var error = (result.Error.Trim() is { Length: > 0 } text ? text : result.Output.Trim()) is { Length: > 0 } message
            ? message
            : $"exit code {result.ExitCode}";
        logger.LogError("helper: {App} --install-extension: {Error}", found.App.Id, error);
        return new HelperInstallOutcome(state, false, error);
    }

    /// <summary>
    ///     Unpacks the ZIP beside the plugin's folder, then puts it in place of the old one; a jar the running IDE holds
    ///     open (Windows) fails the swap until the IDE is closed, and the old plugin stays.
    /// </summary>
    private HelperInstallOutcome InstallPlugin(FoundApp found)
    {
        var zip = Package(IdeHelpers.JetBrainsPackage);
        var plugins = found.HelperFolder!;
        Directory.CreateDirectory(plugins);
        var staging = Path.Combine(plugins, $".{IdeHelpers.JetBrainsPluginName}-{Guid.NewGuid():N}");
        try
        {
            ZipFile.ExtractToDirectory(zip, staging); // refuses an entry that would land outside staging
            var unpacked = Path.Combine(staging, IdeHelpers.JetBrainsPluginName);
            if (!Directory.Exists(unpacked))
                throw new InvalidDataException($"{zip} has no {IdeHelpers.JetBrainsPluginName}/ folder.");

            var target = IdeHelpers.JetBrainsPluginFolder(plugins);
            var old = OldIdeHelpers.JetBrainsPluginFolder(plugins);
            if (Directory.Exists(old)) Directory.Delete(old, true);
            if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.Move(unpacked, target);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }

        logger.LogInformation("helper: plugin {Version} unpacked into {Folder}", IdeHelpers.Version, plugins);
        return new HelperInstallOutcome(IdeHelpers.JetBrainsState(plugins), true, null);
    }

    /// <summary>
    ///     Copies the plugin's folder beside its start-package folder, then puts it in place of the old one, and its loader
    ///     into <c>&lt;data&gt;/site/plugin</c> (<see cref="IdeHelpers.NeovimLoaderFile" />); Neovim loads it at its next
    ///     start.
    /// </summary>
    private HelperInstallOutcome InstallNeovimPlugin(FoundApp found)
    {
        var source = Path.Combine(packages, IdeHelpers.NeovimPackage);
        if (!Directory.Exists(source))
            throw new IOException($"This install carries no {IdeHelpers.NeovimPackage} (in {packages}).");

        var target = found.HelperFolder!;
        var parent = Path.GetDirectoryName(target)!;
        Directory.CreateDirectory(parent);
        var staging = Path.Combine(parent, $".{IdeHelpers.NeovimPluginName}-{Guid.NewGuid():N}");
        try
        {
            CopyFolder(source, staging);
            if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.Move(staging, target);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }

        PlaceNeovimLoader(target);
        File.Delete(OldIdeHelpers.NeovimLoaderPath(target));
        var old = OldIdeHelpers.NeovimPluginFolder(target);
        if (Directory.Exists(old)) Directory.Delete(old, true);
        logger.LogInformation("helper: Neovim plugin {Version} copied into {Folder}", IdeHelpers.Version, target);
        return new HelperInstallOutcome(IdeHelpers.NeovimState(target), true, null);
    }

    /// <summary>The loader from the copied plugin into <c>&lt;data&gt;/site/plugin</c>, through a file beside it.</summary>
    private static void PlaceNeovimLoader(string pluginFolder)
    {
        var source = Path.Combine(pluginFolder, IdeHelpers.NeovimLoaderFolder, IdeHelpers.NeovimLoaderFile);
        if (!File.Exists(source))
            throw new IOException($"The Neovim plugin carries no {IdeHelpers.NeovimLoaderFolder}/{IdeHelpers.NeovimLoaderFile}.");

        var loader = IdeHelpers.NeovimLoaderPath(pluginFolder);
        Directory.CreateDirectory(Path.GetDirectoryName(loader)!);
        var staging = loader + $".{Guid.NewGuid():N}.tmp";
        try
        {
            File.Copy(source, staging);
            File.Move(staging, loader, true);
        }
        finally
        {
            if (File.Exists(staging)) File.Delete(staging);
        }
    }

    private static void CopyFolder(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        foreach (var folder in Directory.GetDirectories(source))
            CopyFolder(folder, Path.Combine(target, Path.GetFileName(folder)));
    }

    /// <exception cref="IOException">This install carries no such package (its plugin was not built).</exception>
    private string Package(string name)
    {
        var path = Path.Combine(packages, name);
        return File.Exists(path) ? path : throw new IOException($"This install carries no {name} (in {packages}).");
    }
}
