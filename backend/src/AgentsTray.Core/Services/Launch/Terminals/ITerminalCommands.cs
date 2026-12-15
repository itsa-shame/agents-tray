using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Terminals;

/// <summary>How a new agent (or <c>claude setup-token</c>) gets a terminal of its own on this OS.</summary>
public interface ITerminalCommands
{
    /// <summary>A terminal running <c>agents-tray-cli run</c> in the request's folder.</summary>
    ProcessStartSpec ForAgent(LaunchRequest request, string cliPath, TerminalTarget target, ServerRun? server = null);

    /// <summary>A new terminal window running <paramref name="program" /> (Neovim) in <paramref name="folder" />.</summary>
    ProcessStartSpec ForProgram(string program, string folder);

    /// <summary>
    ///     A terminal running <c>claude setup-token</c> in <paramref name="folder" /> that stays after it ended: the token
    ///     is printed once, as its last lines. Where the terminal would close with the program (Windows Terminal, Linux
    ///     terminals), <c>agents-tray-cli setup-token</c> runs it and waits for Enter.
    /// </summary>
    ProcessStartSpec ForSetupToken(string claudePath, string cliPath, string folder);

    /// <summary>A terminal running <c>agents-tray-cli switch</c>: one install of an agent moved to another version.</summary>
    ProcessStartSpec ForSwitch(SwitchRequest request, string cliPath);

    /// <summary>A terminal running <c>agents-tray-cli install</c>: an agent installed with one of its documented methods.</summary>
    ProcessStartSpec ForInstall(InstallRequest request, string cliPath);

    /// <summary>A terminal running <c>agents-tray-cli uninstall</c>: one install of an agent removed.</summary>
    ProcessStartSpec ForUninstall(UninstallRequest request, string cliPath);

    /// <summary>
    ///     A terminal running <paramref name="program" /> with its arguments in <paramref name="folder" />: <c>ssh -t</c>
    ///     to a server for a sign-in or a CLI's install there. <paramref name="keepWindow" />: the window stays after the
    ///     program ended (setup-token's token is read from it); else it may close once nothing runs in it.
    /// </summary>
    ProcessStartSpec ForCommand(string program, IReadOnlyList<string> arguments, string folder, bool keepWindow);
}