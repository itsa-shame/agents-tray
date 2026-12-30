using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Terminals;

/// <summary>How a new agent (or a sign-in, an install) gets a terminal of its own on this OS.</summary>
public interface ITerminalCommands
{
    /// <summary>A terminal running <c>agents-toolkit-cli run</c> in the request's folder.</summary>
    ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target, ServerRun? server = null);

    /// <summary>A new terminal window running <paramref name="program" /> (Neovim) in <paramref name="folder" />.</summary>
    ProcessStartSpec ForProgram(string program, string folder);

    /// <summary>A terminal running <c>agents-toolkit-cli switch</c>: one install of an agent moved to another version.</summary>
    ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath);

    /// <summary>A terminal running <c>agents-toolkit-cli install</c>: an agent installed with one of its documented methods.</summary>
    ProcessStartSpec ForInstall(InstallRequest request, string cliPath);

    /// <summary>A terminal running <c>agents-toolkit-cli uninstall</c>: one install of an agent removed.</summary>
    ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath);

    /// <summary>
    ///     A terminal running <paramref name="program" /> with its arguments in <paramref name="folder" />: <c>ssh -t</c>
    ///     to a server for a sign-in or a CLI's install there; the window may close once nothing runs in it.
    /// </summary>
    ProcessStartSpec ForCommand(string program, IReadOnlyList<string> arguments, string folder);
}