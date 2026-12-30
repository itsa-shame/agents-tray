namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     macOS: osascript could not open the terminal for a launch that had already been reported as started. What macOS
///     answers about the permission tells a refusal or an unanswered question apart from any other failure.
/// </summary>
public sealed record ScriptFailure(AutomationPermission Permission, string Error);
