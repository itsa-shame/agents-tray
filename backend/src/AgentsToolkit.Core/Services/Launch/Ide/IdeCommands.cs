using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Apps.Models;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Ide;

/// <summary>
///     The IDEs' own launchers: a folder opened (or its window brought forward when it is open already), the extension
///     installed into a VS Code build.
/// </summary>
public static class IdeCommands
{
    /// <summary>The folder in the IDE: a new window for it, or the window it is open in.</summary>
    /// <exception cref="ArgumentException">Not an IDE, or a folder that is not a full path.</exception>
    public static ProcessStartSpec OpenFolder(HostOs os, FoundApp found, string folder)
    {
        TerminalCommands.RequireFullPath(os, folder, nameof(folder));
        var app = found.App;
        return app.Kind switch
        {
            // open hands the folder to the running app as a document: VS Code opens it in a window of its own.
            LaunchAppKind.VsCode when os == HostOs.MacOS => ProcessStartSpec.Of(MacTerminalCommands.Open, "-a", app.Path,
                folder),
            LaunchAppKind.VsCode => new ProcessStartSpec(app.Path, ["--new-window", folder],
                ProcessStartSpec.NoEnvironment, folder),
            // The launcher passes the folder to a running instance, which opens the project or brings it forward.
            LaunchAppKind.JetBrains => new ProcessStartSpec(found.Cli ?? app.Path, [folder],
                ProcessStartSpec.NoEnvironment, folder),
            _ => throw new ArgumentException($"Not an IDE: {app.Id}", nameof(found))
        };
    }

    /// <summary>
    ///     <c>--install-extension &lt;vsix&gt; --force</c> through the build's command-line entry: on Windows the build's
    ///     executable running its cli.js as Node (what its code.cmd does); elsewhere its script.
    /// </summary>
    /// <exception cref="ArgumentException">Not a VS Code build, or one without a command-line entry.</exception>
    public static ProcessStartSpec InstallExtension(HostOs os, FoundApp found, string vsix)
    {
        if (found.App.Kind != LaunchAppKind.VsCode || found.Cli is not { } cli)
            throw new ArgumentException($"No command line to install an extension with: {found.App.Id}", nameof(found));

        return Code(os, found, cli, ["--install-extension", vsix, "--force"]);
    }

    /// <summary><c>--uninstall-extension &lt;id&gt;</c>, the same way.</summary>
    /// <exception cref="ArgumentException">A VS Code build without a command-line entry.</exception>
    public static ProcessStartSpec UninstallExtension(HostOs os, FoundApp found, string id)
    {
        return Code(os, found, found.Cli ?? throw new ArgumentException($"No command line: {found.App.Id}", nameof(found)),
            ["--uninstall-extension", id]);
    }

    private static ProcessStartSpec Code(HostOs os, FoundApp found, string cli, string[] arguments)
    {
        return os == HostOs.Windows
            ? new ProcessStartSpec(found.App.Path, [cli, .. arguments],
                new Dictionary<string, string?> { ["ELECTRON_RUN_AS_NODE"] = "1" }, null)
            : new ProcessStartSpec(cli, arguments, ProcessStartSpec.NoEnvironment, null);
    }
}
