namespace AgentsToolkit.Core.Services.Remote.Askpass;

/// <summary>
///     Which of ssh's askpass prompts the setup password answers: a login's password prompt (<c>user@host's password:</c>,
///     keyboard-interactive's <c>Password:</c>), never a key's passphrase, a host key question, a new password, or a
///     one-time code (an OTP module's prompt may say "password" too: answering it would spend an attempt on the wrong
///     secret).
/// </summary>
public static class AskpassPrompts
{
    private static readonly string[] Refused = ["new password", "passphrase", "one-time", "verification"];

    public static bool IsPassword(string prompt)
    {
        return prompt.Contains("password", StringComparison.OrdinalIgnoreCase) &&
               !Refused.Any(word => prompt.Contains(word, StringComparison.OrdinalIgnoreCase)) &&
               !HasWord(prompt, "OTP");
    }

    /// <summary>Whether <paramref name="word" /> stands in the prompt as a word of its own (OTP, not "otpauth" or "dotProduct").</summary>
    private static bool HasWord(string prompt, string word)
    {
        for (var at = prompt.IndexOf(word, StringComparison.OrdinalIgnoreCase); at >= 0;
             at = prompt.IndexOf(word, at + 1, StringComparison.OrdinalIgnoreCase))
        {
            var before = at == 0 || !char.IsLetterOrDigit(prompt[at - 1]);
            var end = at + word.Length;
            var after = end == prompt.Length || !char.IsLetterOrDigit(prompt[end]);
            if (before && after) return true;
        }

        return false;
    }
}
