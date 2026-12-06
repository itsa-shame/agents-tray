namespace AgentsTray.Core.Processes;

/// <summary>What a short helper command (security, secret-tool, ps, osascript, hyprctl) printed.</summary>
public sealed record CommandResult(int ExitCode, string Output, string Error)
{
    public bool Succeeded => ExitCode == 0;

    public static CommandResult NotStarted(string error)
    {
        return new CommandResult(-1, "", error);
    }
}