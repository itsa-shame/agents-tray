namespace AgentsToolkit.Domain.Launch.Methods;

/// <summary>What kind of app a launch method opens: the agent runs in its window, or in its integrated terminal.</summary>
public enum LaunchAppKind
{
    /// <summary>A terminal emulator: the agent's CLI runs in a new window or tab of it.</summary>
    Terminal,

    /// <summary>A VS Code build (Code, Insiders, VSCodium, Cursor): its integrated terminal, through the tray's extension.</summary>
    VsCode,

    /// <summary>A JetBrains IDE: its integrated terminal, through the tray's plugin.</summary>
    JetBrains,

    /// <summary>Neovim: a tab of its <c>:terminal</c>, through the tray's plugin (Neovim itself runs in a terminal).</summary>
    Neovim
}

public static class LaunchAppKinds
{
    public static bool IsIde(LaunchAppKind kind)
    {
        return kind != LaunchAppKind.Terminal;
    }
}
