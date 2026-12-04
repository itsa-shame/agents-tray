using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

/// <summary>
///     Linux Secret Service (GNOME Keyring, KWallet, KeePassXC) through secret-tool, which reads the secret from
///     stdin.
/// </summary>
public sealed class SecretServiceKeySource(ICommandRunner runner) : CommandKeySource(runner)
{
    public const string SecretTool = "secret-tool";

    protected override string StoreName => "the Secret Service (secret-tool)";

    protected override CommandResult Read()
    {
        return Runner.Run(ProcessStartSpec.Of(SecretTool, "lookup", "service", Service, "account", Account));
    }

    protected override CommandResult Write(string hexKey)
    {
        return Runner.Run(
            ProcessStartSpec.Of(SecretTool, "store", "--label=Agents tray", "service", Service, "account", Account),
            hexKey);
    }
}