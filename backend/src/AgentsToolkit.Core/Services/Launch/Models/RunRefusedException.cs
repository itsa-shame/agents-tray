namespace AgentsToolkit.Core.Services.Launch.Models;

/// <summary>
///     Why a run cannot start: the agent is not found, the subscription is not set up in the tray app, its token cannot
///     be read or its folder made. The message is the user's to read.
/// </summary>
public sealed class RunRefusedException(string message, Exception? inner = null) : Exception(message, inner);