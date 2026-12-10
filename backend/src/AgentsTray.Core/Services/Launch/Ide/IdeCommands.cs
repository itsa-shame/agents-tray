using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Apps.Models;
using AgentsTray.Core.Services.Launch.Terminals;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Ide;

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

        string[] install = ["--install-extension", vsix, "--force"];
        return os == HostOs.Windows
            ? new ProcessStartSpec(found.App.Path, [cli, .. install],
                new Dictionary<string, string?> { ["ELECTRON_RUN_AS_NODE"] = "1" }, null)
            : new ProcessStartSpec(cli, install, ProcessStartSpec.NoEnvironment, null);
    }
}
