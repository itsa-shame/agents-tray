namespace AgentsTray.Core.Services.Launch.Models;

/// <summary>What macOS (TCC, "Automation") answers about the app sending Apple events to a terminal app.</summary>
public enum AutomationPermission
{
    Granted,
    Denied,

    /// <summary>Nobody has been asked yet (or the grant belongs to an older signature).</summary>
    NotDetermined,

    /// <summary>The terminal does not run, so it cannot be asked about: macOS asks the first time the app uses it.</summary>
    NotRunning,

    /// <summary>The question stayed unanswered for the whole wait.</summary>
    NoAnswer,

    Failed
}