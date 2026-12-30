using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>What a prompt an agent gives for another one must be, in a session and headless.</summary>
public static class PromptRules
{
    public const int MaxLength = 100_000;

    /// <exception cref="BackendException">The prompt is empty or too long, or the launch takes none.</exception>
    public static void Check(LaunchRequest request, string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new BackendException(BackendErrorCode.InvalidArgument, "The prompt is empty.");
        if (prompt.Length > MaxLength)
            throw new BackendException(BackendErrorCode.InvalidArgument,
                $"The prompt is longer than {MaxLength} characters.");
        if (request.SignIn)
            throw new BackendException(BackendErrorCode.InvalidArgument, "A sign-in takes no prompt.");
    }
}
