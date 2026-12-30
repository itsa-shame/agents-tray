namespace AgentsToolkit.Core.Services.Remote.Askpass;

/// <summary>
///     The variables that make ssh ask the tray's CLI for a password (docs/remote-agents/PLAN.md, decision 10):
///     <c>SSH_ASKPASS</c> names the CLI itself (the Windows client starts no script), <c>SSH_ASKPASS_REQUIRE=force</c>
///     uses it without a display, and the CLI finds the password in the backend by a reference and the backend's
///     channel folder.
/// </summary>
public static class AskpassEnvironment
{
    public const string AskpassVariable = "SSH_ASKPASS";

    public const string RequireVariable = "SSH_ASKPASS_REQUIRE";

    /// <summary>The ticket's reference: set, it makes the CLI answer as the askpass helper whatever its arguments are.</summary>
    public const string ReferenceVariable = "AGENTS_TOOLKIT_ASKPASS";

    /// <summary>The folder of the backend's channel that holds the password.</summary>
    public const string InstanceVariable = "AGENTS_TOOLKIT_INSTANCE";

    private const string Force = "force";

    /// <param name="cli">The tray's CLI, the executable itself.</param>
    /// <param name="reference">The ticket's reference.</param>
    /// <param name="instanceDir">The backend's channel folder.</param>
    public static IReadOnlyDictionary<string, string?> For(string cli, string reference, string instanceDir)
    {
        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [AskpassVariable] = cli,
            [RequireVariable] = Force,
            [ReferenceVariable] = reference,
            [InstanceVariable] = instanceDir
        };
    }
}
