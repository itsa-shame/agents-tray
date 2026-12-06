using AgentsTray.Sandbox.Helpers;
using AgentsTray.Sandbox.Logging;
using AgentsTray.Sandbox.Storage.Keys;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Sandbox.Emulators.Tools;

/// <summary>
///     Plays macOS' <c>/usr/bin/security</c> (mapped to the sandbox's <c>bin</c>) for generic passwords:
///     <c>find-generic-password -s &lt;service&gt; -a &lt;account&gt; -w</c> prints the secret (exit 44 with the
///     Keychain's message when there is none); <c>add-generic-password [-U] -s … -a … [-l …] -w &lt;secret&gt;</c> stores
///     it, given on the command line or as a line of <c>security -i</c>'s input; <c>delete-generic-password</c> removes it.
///     Items live in the sandbox's <see cref="KeyRing" />; the secret is printed to the terminal only, never logged.
/// </summary>
/// <param name="ring">The sandbox's key store; null outside a sandbox, which refuses every command.</param>
public sealed class SecurityTool(IReadOnlyList<string> args, KeyRing? ring, TextReader input, ILogger<SecurityTool> logger)
    : IEmulator
{
    public const string Name = "security";
    public const int NotFound = 44;
    public const int Usage = 2;
    public const int AlreadyExists = 45;
    private const string NotFoundMessage =
        "security: SecKeychainSearchCopyNext: The specified item could not be found in the keychain.";

    public Task<int> RunAsync()
    {
        return Task.FromResult(Run());
    }

    public int Run()
    {
        if (ring is null) return ExitCodes.OutsideSandbox;
        if (args.Count > 0 && args[0] == "-i") return Interactive(ring);

        return Command(ring, args);
    }

    /// <summary>The options with their values (<c>-s x</c>) and the flags (<c>-U</c>, <c>-w</c> alone) mapped to "".</summary>
    private static Dictionary<string, string> Options(IReadOnlyList<string> words)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < words.Count; i++)
        {
            var word = words[i];
            if (!word.StartsWith('-')) continue;

            var takesValue = word is "-s" or "-a" or "-l" or "-w" or "-c" or "-D" or "-j";
            if (takesValue && i + 1 < words.Count && !words[i + 1].StartsWith('-'))
                options[word] = words[++i];
            else
                options[word] = "";
        }

        return options;
    }

    private int Interactive(KeyRing keys)
    {
        var status = 0;
        while (input.ReadLine() is { } line)
        {
            var words = ShellWords.Split(line);
            if (words.Count == 0) continue;
            if (words[0] is "quit" or "exit") break;

            status = Command(keys, words);
        }

        return status;
    }

    private int Command(KeyRing keys, IReadOnlyList<string> words)
    {
        if (words.Count == 0) return Usage;

        var options = Options(words.Skip(1).ToList());
        if (!options.TryGetValue("-s", out var service)) return Usage;

        var key = KeyRing.KeyOf(new Dictionary<string, string>
        {
            ["service"] = service, ["account"] = options.GetValueOrDefault("-a", "")
        });
        switch (words[0])
        {
            case "find-generic-password":
                if (keys.Find(key) is not { } secret)
                {
                    logger.LogError(NotFoundMessage);
                    return NotFound;
                }

                logger.LogSecret(secret);
                return 0;
            case "add-generic-password":
                if (!options.TryGetValue("-w", out var password)) return Usage;
                if (keys.Find(key) is not null && !options.ContainsKey("-U"))
                {
                    logger.LogError(
                        "security: SecKeychainItemCreateFromContent: The specified item already exists in the keychain.");
                    return AlreadyExists;
                }

                keys.Store(key, password);
                return 0;
            case "delete-generic-password":
                if (keys.Remove(key)) return 0;

                logger.LogError(NotFoundMessage);
                return NotFound;
            default:
                logger.LogError("security (emulated): {Command} is not played.", words[0]);
                return Usage;
        }
    }
}
