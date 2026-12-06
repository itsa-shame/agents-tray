namespace AgentsTray.Core.Services.Subscriptions.Models;

public sealed class TokenProtectionException(string message, Exception? inner = null) : Exception(message, inner);