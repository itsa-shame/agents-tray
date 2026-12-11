namespace AgentsTray.Core.Services.Remote.Askpass;

/// <summary>
///     Which of ssh's askpass prompts the setup password answers: a login's password prompt (<c>user@host's password:</c>,
///     keyboard-interactive's <c>Password:</c>), never a key's passphrase, a host key question or a new password.
/// </summary>
public static class AskpassPrompts
{
    public static bool IsPassword(string prompt)
    {
        return prompt.Contains("password", StringComparison.OrdinalIgnoreCase) &&
               !prompt.Contains("new password", StringComparison.OrdinalIgnoreCase) &&
               !prompt.Contains("passphrase", StringComparison.OrdinalIgnoreCase);
    }
}
