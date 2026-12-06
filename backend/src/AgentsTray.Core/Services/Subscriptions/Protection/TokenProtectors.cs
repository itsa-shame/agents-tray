using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

public static class TokenProtectors
{
    /// <summary>DPAPI on Windows; AES-GCM with a Keychain or Secret Service key elsewhere.</summary>
    public static ITokenProtector For(HostOs os, ICommandRunner runner)
    {
        return os switch
        {
            HostOs.Windows when OperatingSystem.IsWindows() => new DpapiTokenProtector(),
            HostOs.MacOS => new AesGcmTokenProtector(new KeychainKeySource(runner)),
            HostOs.Linux => new AesGcmTokenProtector(new SecretServiceKeySource(runner)),
            _ => throw new PlatformNotSupportedException($"No token protection for {os} on this machine.")
        };
    }

    public static ITokenProtector ForCurrentHost()
    {
        return For(Host.Current, new ProcessCommandRunner());
    }
}