namespace AgentsToolkit.Sandbox.Services.Ssh.Models;

/// <summary>
///     ssh's command line as OpenSSH reads it: options (a value after those that take one, <c>-o Key=Value</c> or
///     <c>-o "Key Value"</c>), the destination (<c>[user@]host</c>), options after it too, then the remote command — the
///     words after <c>--</c> or after the destination, joined by spaces as ssh sends them.
/// </summary>
/// <param name="Options">The <c>-o</c> options by keyword (lower case), the first value of each, as ssh takes the first.</param>
public sealed record SshArguments(
    string Destination,
    IReadOnlyDictionary<string, string> Options,
    IReadOnlyList<string> Identities,
    string? ConfigFile,
    int? Port,
    string? User,
    bool Terminal,
    bool NoTerminal,
    string Command)
{
    private static readonly HashSet<char> WithValue = ['B', 'b', 'c', 'D', 'E', 'e', 'F', 'I', 'i', 'J', 'L', 'l', 'm', 'O', 'o', 'p', 'Q', 'R', 'S', 'W', 'w'];

    /// <exception cref="FormatException">No destination, or an option that lacks its value.</exception>
    public static SshArguments Parse(IReadOnlyList<string> args)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var identities = new List<string>();
        string? config = null, user = null, destination = null;
        int? port = null;
        bool terminal = false, noTerminal = false;
        var i = 0;
        for (; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg == "--")
            {
                i++;
                break;
            }

            if (arg.Length < 2 || arg[0] != '-')
            {
                if (destination is not null) break;
                destination = arg;
                continue;
            }

            var flag = arg[1];
            if (!WithValue.Contains(flag))
            {
                terminal |= arg.Contains('t');
                noTerminal |= arg.Contains('T');
                continue;
            }

            var value = arg.Length > 2 ? arg[2..] : ++i < args.Count ? args[i] : throw new FormatException($"ssh: option requires an argument -- {flag}");
            switch (flag)
            {
                case 'o':
                    AddOption(options, value);
                    break;
                case 'F':
                    config = value;
                    break;
                case 'i':
                    identities.Add(value);
                    break;
                case 'p':
                    port = int.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case 'l':
                    user = value;
                    break;
            }
        }

        if (destination is null) throw new FormatException("usage: ssh [-46AaCfGgKkMNnqsTtVvXxYy] destination [command]");

        return new SshArguments(destination, options, identities, config, port, user, terminal, noTerminal,
            string.Join(' ', args.Skip(i)));
    }

    /// <summary>The value of an <c>-o</c> option given on the command line; null when it was not.</summary>
    public string? Option(string keyword)
    {
        return Options.TryGetValue(keyword, out var value) ? value : null;
    }

    private static void AddOption(Dictionary<string, string> options, string text)
    {
        var separator = text.IndexOfAny(['=', ' ']);
        if (separator <= 0) throw new FormatException($"command-line line 0: missing argument: {text}");

        options.TryAdd(text[..separator].Trim(), text[(separator + 1)..].Trim());
    }
}
