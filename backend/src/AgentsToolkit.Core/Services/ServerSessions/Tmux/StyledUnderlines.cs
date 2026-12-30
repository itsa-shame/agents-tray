using System.Globalization;

namespace AgentsToolkit.Core.Services.ServerSessions.Tmux;

/// <summary>
///     Whether the terminal a server's session is shown in draws styled underlines: tmux's <c>usstyle</c> feature
///     (curly, double, dotted and dashed underlines and an underline's colour). The tray's <c>tmux.conf</c> claims it for
///     no terminal: macOS Terminal reads tmux's curly underline (<c>ESC[4:3m</c>) as a yellow background, and its
///     <c>TERM</c> is <c>xterm-256color</c> like Windows Terminal's. Without the claim tmux 3.6 sends nothing for a curly
///     underline and drops an underline's colour, so the local runner gives the feature back, through
///     <c>attach</c>'s <see cref="AttachCommands.StyledUnderlinesFlag" /> and tmux's <c>-T usstyle</c>, to the
///     terminals measured to draw it (docs/remote-agents/measurements/s3-tmux.md, part H): Windows Terminal and VTE's
///     (Ptyxis, GNOME Terminal), told by the variables they set in their own shells. A terminal that names itself
///     (<c>TERM_PROGRAM</c>, <c>TERMINAL_EMULATOR</c>: macOS Terminal, VS Code's, JetBrains') is that terminal, whatever
///     else its environment inherited from the terminal that started the tray.
/// </summary>
public static class StyledUnderlines
{
    /// <summary>tmux's feature name, for its <c>-T</c>.</summary>
    public const string Feature = "usstyle";

    /// <summary>Windows Terminal sets it in each tab's environment.</summary>
    public const string WindowsTerminalVariable = "WT_SESSION";

    /// <summary>VTE sets its version as a number: 8400 for 0.84.</summary>
    public const string VteVariable = "VTE_VERSION";

    /// <summary>VTE draws curly underlines and an underline's colour from 0.52 on.</summary>
    public const int FirstVte = 5200;

    /// <summary>Variables a terminal sets to name itself.</summary>
    public static readonly IReadOnlyList<string> NameVariables = ["TERM_PROGRAM", "TERMINAL_EMULATOR"];

    /// <summary>True when the terminal of this environment draws tmux's styled underlines right.</summary>
    public static bool Drawn(Func<string, string?> environment)
    {
        if (NameVariables.Any(name => !string.IsNullOrEmpty(environment(name)))) return false;
        if (!string.IsNullOrEmpty(environment(WindowsTerminalVariable))) return true;
        return int.TryParse(environment(VteVariable), NumberStyles.None, CultureInfo.InvariantCulture, out var vte) &&
               vte >= FirstVte;
    }
}
