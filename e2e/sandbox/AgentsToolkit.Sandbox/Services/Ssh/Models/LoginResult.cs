namespace AgentsToolkit.Sandbox.Services.Ssh.Models;

/// <summary>A login's outcome: through (by which method), or refused with what ssh prints and its exit code.</summary>
public sealed record LoginResult(bool Through, string Method, IReadOnlyList<string> Errors, int ExitCode)
{
    public static LoginResult By(string method)
    {
        return new LoginResult(true, method, [], 0);
    }

    public static LoginResult Refused(IReadOnlyList<string> errors, int exitCode)
    {
        return new LoginResult(false, "none", errors, exitCode);
    }
}
