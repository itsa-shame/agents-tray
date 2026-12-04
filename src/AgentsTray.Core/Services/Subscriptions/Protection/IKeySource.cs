using AgentsTray.Core.Services.Subscriptions.Models;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

/// <summary>The 256-bit key that encrypts subscription tokens, kept by the operating system for the user.</summary>
public interface IKeySource
{
    /// <summary>The key; creates and stores it on first use.</summary>
    byte[] GetOrCreateKey();

    /// <summary>The key; throws <see cref="TokenProtectionException" /> when there is none.</summary>
    byte[] GetExistingKey();
}