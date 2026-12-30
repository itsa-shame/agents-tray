using AgentsToolkit.Core.Processes;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Settings.Keys;

/// <summary>
///     The key in the system's key store through its own tool, macOS's Keychain (<c>security</c>) or Linux's Secret Service
///     (<c>secret-tool</c>): the tool makes and reads the item, so neither the app nor the CLI is asked about. The key goes
///     through standard input, never a command line. Where the store takes no key (a session over ssh, no key ring), it
///     is kept in <paramref name="fallback" />, which from then on is where it is looked for first.
/// </summary>
public sealed class StoreDatabaseKey(
    ICommandRunner runner,
    ProcessStartSpec read,
    Func<string, (ProcessStartSpec Command, string Input)> write,
    IDatabaseKey fallback) : IDatabaseKey
{
    public const string SecurityTool = "/usr/bin/security";
    public const string SecretTool = "secret-tool";
    private const string Service = "AgentsToolkit";
    private const string Account = "settings-key";
    private const string Label = "Agents Toolkit settings";

    public static StoreDatabaseKey Keychain(ICommandRunner runner, IDatabaseKey fallback)
    {
        return new StoreDatabaseKey(runner,
            ProcessStartSpec.Of(SecurityTool, "find-generic-password", "-s", Service, "-a", Account, "-w"),
            // "security -i" reads its commands from standard input.
            key => (ProcessStartSpec.Of(SecurityTool, "-i"),
                $"add-generic-password -s {Service} -a {Account} -l \"{Label}\" -w {key}\n"), fallback);
    }

    public static StoreDatabaseKey SecretService(ICommandRunner runner, IDatabaseKey fallback)
    {
        return new StoreDatabaseKey(runner,
            ProcessStartSpec.Of(SecretTool, "lookup", "service", Service, "account", Account),
            key => (ProcessStartSpec.Of(SecretTool, "store", $"--label={Label}", "service", Service, "account", Account),
                key), fallback);
    }

    public string? Existing()
    {
        return fallback.Existing() ?? Read();
    }

    public string GetOrCreate()
    {
        if (Existing() is { } existing) return existing;

        var key = KeyText.New();
        var (command, input) = write(key);
        // Read back: a store may report success without keeping the item.
        return runner.Run(command, input).Succeeded && Read() == key ? key : fallback.GetOrCreate();
    }

    private string? Read()
    {
        var result = runner.Run(read);
        return result.Succeeded ? KeyText.Parse(result.Output) : null;
    }
}
