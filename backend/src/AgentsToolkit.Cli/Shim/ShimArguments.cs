namespace AgentsToolkit.Cli.Shim;

/// <summary>
///     An ssh or scp command line as Mutagen and git give it: options (kept, but a port), then the host (for scp the
///     source file), then the rest (ssh: the remote command's words; scp: the destination).
/// </summary>
internal sealed record ShimArguments(IReadOnlyList<string> Options, string? Port, string Host, IReadOnlyList<string> Rest)
{
    /// <summary>Null when there is no host.</summary>
    /// <param name="withValue">Options whose value is the next argument.</param>
    public static ShimArguments? Parse(IReadOnlyList<string> args, IReadOnlySet<string> withValue)
    {
        var options = new List<string>();
        string? port = null;
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg == "--")
                return i + 1 < args.Count ? new ShimArguments(options, port, args[i + 1], args.Skip(i + 2).ToList()) : null;

            if (!arg.StartsWith('-') || arg.Length == 1)
                return new ShimArguments(options, port, arg, args.Skip(i + 1).ToList());

            if (arg is "-p" or "-P" && i + 1 < args.Count) port = args[++i];
            else if (withValue.Contains(arg) && i + 1 < args.Count)
            {
                if (arg != "-F") options.AddRange([arg, args[i + 1]]);
                i++;
            }
            else if (!arg.StartsWith("-F", StringComparison.Ordinal)) options.Add(arg);
        }

        return null;
    }
}
