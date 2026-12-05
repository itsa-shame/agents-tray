namespace AgentsTray.Sandbox.Tools.Keys;

/// <summary>
///     Plays libsecret's <c>secret-tool</c> (first on the sandbox's PATH on Linux): <c>lookup &lt;attr&gt; &lt;value&gt;…</c>
///     prints the secret with no newline (exit 1, silent, when there is none); <c>store --label=… &lt;attr&gt;
///     &lt;value&gt;…</c> reads the secret from its input; <c>clear &lt;attr&gt; &lt;value&gt;…</c> removes it. Items live in
///     the sandbox's <see cref="KeyRing" />.
/// </summary>
public sealed class SecretTool(IReadOnlyList<string> args, KeyRing ring, TextReader input)
{
    public const int Missing = 1;
    public const int Usage = 2;

    public int Run()
    {
        if (args.Count == 0) return Usage;

        var rest = args.Skip(1).Where(arg => !arg.StartsWith("--", StringComparison.Ordinal)).ToList();
        if (rest.Count == 0 || rest.Count % 2 != 0)
        {
            Console.Error.WriteLine("secret-tool (emulated): attributes come in name value pairs.");
            return Usage;
        }

        var key = KeyRing.KeyOf(Enumerable.Range(0, rest.Count / 2)
            .Select(i => new KeyValuePair<string, string>(rest[2 * i], rest[2 * i + 1])));
        switch (args[0])
        {
            case "lookup":
                if (ring.Find(key) is not { } secret) return Missing;

                Console.Write(secret);
                return 0;
            case "store":
                var stored = input.ReadToEnd().TrimEnd('\r', '\n');
                if (stored.Length == 0) return Usage;

                ring.Store(key, stored);
                return 0;
            case "clear":
                ring.Remove(key);
                return 0;
            default:
                Console.Error.WriteLine($"secret-tool (emulated): {args[0]} is not played.");
                return Usage;
        }
    }
}
