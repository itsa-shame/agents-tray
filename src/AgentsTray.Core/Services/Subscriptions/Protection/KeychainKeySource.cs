using System.Globalization;
using AgentsTray.Core.IO;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Accounts;

namespace AgentsTray.Core.Services.Subscriptions.Protection;

/// <summary>
///     macOS Keychain through /usr/bin/security. The item is created by the security tool itself, so the
///     tray app and the CLI (both reading through it) get the key without a Keychain prompt.
/// </summary>
public sealed class KeychainKeySource(ICommandRunner runner) : CommandKeySource(runner)
{
    public const string SecurityTool = "/usr/bin/security";

    protected override string StoreName => "the macOS Keychain";

    protected override CommandResult Read()
    {
        return Runner.Run(
            ProcessStartSpec.Of(SecurityTool, "find-generic-password", "-s", Service, "-a", Account, "-w"));
    }

    /// <summary>"security -i" reads its commands from stdin; the hex key has no spaces to quote.</summary>
    protected override CommandResult Write(string hexKey)
    {
        return Runner.Run(ProcessStartSpec.Of(SecurityTool, "-i"),
            string.Create(CultureInfo.InvariantCulture,
                $"add-generic-password -U -s {Service} -a {Account} -l \"Agents tray\" -w {hexKey}\n"));
    }
}