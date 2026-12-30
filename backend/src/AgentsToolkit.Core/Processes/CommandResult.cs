namespace AgentsToolkit.Core.Processes;

/// <summary>What a short helper command (ps, osascript, hyprctl, tmux) printed.</summary>
public sealed record CommandResult(int ExitCode, string Output, string Error)
{
    public bool Succeeded => ExitCode == 0;

    public static CommandResult NotStarted(string error)
    {
        return new CommandResult(-1, "", error);
    }
}