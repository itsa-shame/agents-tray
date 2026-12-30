namespace AgentsToolkit.Core.Services.Sessions.Processes;

/// <summary>Reading another process's command line the way the agents' own argument parsers do.</summary>
public static class CommandLineArgs
{
    /// <summary>A flag without its <c>=value</c>.</summary>
    public static string FlagName(string argument)
    {
        var equals = argument.IndexOf('=');
        return equals > 0 ? argument[..equals] : argument;
    }

    public static string? FirstPositional(IReadOnlyList<string> arguments, IReadOnlySet<string> valueFlags)
    {
        return Positionals(arguments, valueFlags).FirstOrDefault();
    }

    /// <summary>The arguments that are no flag nor a flag's value; everything after <c>--</c>.</summary>
    /// <param name="valueFlags">The flags that take the next argument as their value.</param>
    public static IEnumerable<string> Positionals(IReadOnlyList<string> arguments, IReadOnlySet<string> valueFlags)
    {
        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            if (argument == "--")
            {
                foreach (var rest in arguments.Skip(i + 1)) yield return rest;

                yield break;
            }

            if (argument.StartsWith('-'))
            {
                if (valueFlags.Contains(argument)) i++;

                continue;
            }

            yield return argument;
        }
    }
}