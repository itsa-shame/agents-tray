namespace AgentsTray.Sandbox.Tools.Keys;

/// <summary>
///     Plays macOS' <c>/usr/bin/security</c> (mapped to the sandbox's <c>bin</c>) for generic passwords:
///     <c>find-generic-password -s &lt;service&gt; -a &lt;account&gt; -w</c> prints the secret (exit 44 with the
///     Keychain's message when there is none); <c>add-generic-password [-U] -s … -a … [-l …] -w &lt;secret&gt;</c> stores
///     it, given on the command line or as a line of <c>security -i</c>'s input; <c>delete-generic-password</c> removes it.
///     Items live in the sandbox's <see cref="KeyRing" />.
/// </summary>
public sealed class SecurityTool(IReadOnlyList<string> args, KeyRing ring, TextReader input)
{
    public const int NotFound = 44;
    public const int Usage = 2;
    public const int AlreadyExists = 45;
    private const string NotFoundMessage =
        "security: SecKeychainSearchCopyNext: The specified item could not be found in the keychain.";

    public int Run()
    {
        if (args.Count > 0 && args[0] == "-i") return Interactive();

        return Command(args);
    }

    private int Interactive()
    {
        var status = 0;
        while (input.ReadLine() is { } line)
        {
            var words = ShellWords.Split(line);
            if (words.Count == 0) continue;
            if (words[0] is "quit" or "exit") break;

            status = Command(words);
        }

        return status;
    }

    private int Command(IReadOnlyList<string> words)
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
                if (ring.Find(key) is not { } secret)
                {
                    Console.Error.WriteLine(NotFoundMessage);
                    return NotFound;
                }

                Console.WriteLine(secret);
                return 0;
            case "add-generic-password":
                if (!options.TryGetValue("-w", out var password)) return Usage;
                if (ring.Find(key) is not null && !options.ContainsKey("-U"))
                {
                    Console.Error.WriteLine(
                        "security: SecKeychainItemCreateFromContent: The specified item already exists in the keychain.");
                    return AlreadyExists;
                }

                ring.Store(key, password);
                return 0;
            case "delete-generic-password":
                if (ring.Remove(key)) return 0;

                Console.Error.WriteLine(NotFoundMessage);
                return NotFound;
            default:
                Console.Error.WriteLine($"security (emulated): {words[0]} is not played.");
                return Usage;
        }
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
}
