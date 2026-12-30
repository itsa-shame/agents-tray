using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Cli.Commands;

/// <summary>
///     The command line after the command's name: options with a value ("--agent codex"), flags on their own
///     ("--sign-in") and, for a command that takes them, values on their own (askpass's prompt). <see cref="Read" />
///     checks the shape (an unknown name, a name given twice, an option without its value, a value too many), the readers
///     check the values. Every problem is a <see cref="CommandFailure" /> with the usage exit code that names the argument.
/// </summary>
internal sealed class Arguments
{
    /// <summary>The values given on their own, in their order.</summary>
    public IReadOnlyList<string> Positionals { get; }

    /// <summary>Everything after <c>--</c>, as it was given, for a command that hands it on (ssh's arguments).</summary>
    public IReadOnlyList<string> Passed { get; }

    public const string PassMark = "--";

    private const string AgentOption = "--agent";

    private readonly IReadOnlyDictionary<string, string?> _given;

    private Arguments(IReadOnlyDictionary<string, string?> given, IReadOnlyList<string> positionals,
        IReadOnlyList<string> passed)
    {
        _given = given;
        Positionals = positionals;
        Passed = passed;
    }

    /// <summary>Reads the arguments after the command's name.</summary>
    /// <param name="args">The arguments after the command's name.</param>
    /// <param name="options">The names that take a value.</param>
    /// <param name="flags">The names that stand on their own.</param>
    /// <param name="maxPositionals">How many values on their own the command takes (none: every value is a name's).</param>
    /// <param name="passes">Whether the command takes <c>--</c> and hands on what follows it (<see cref="Passed" />).</param>
    public static Arguments Read(IReadOnlyList<string> args, IReadOnlyCollection<string> options,
        IReadOnlyCollection<string> flags, int maxPositionals = 0, bool passes = false)
    {
        var given = new Dictionary<string, string?>(StringComparer.Ordinal);
        var positionals = new List<string>();
        var rest = new Queue<string>(args);
        while (rest.TryDequeue(out var name))
        {
            if (passes && name == PassMark) return new Arguments(given, positionals, [.. rest]);

            string? value;
            if (flags.Contains(name))
            {
                value = null;
            }
            else if (options.Contains(name))
            {
                value = TakeValue(name, rest);
            }
            else if (positionals.Count < maxPositionals && !name.StartsWith("--", StringComparison.Ordinal))
            {
                positionals.Add(name);
                continue;
            }
            else
            {
                throw Problem($"Unexpected argument: {name}");
            }

            if (!given.TryAdd(name, value)) throw Problem($"{name} is given twice.");
        }

        return new Arguments(given, positionals, []);
    }

    public bool Has(string flag)
    {
        return _given.ContainsKey(flag);
    }

    /// <summary>The option's value; null when it is not given.</summary>
    public string? Optional(string option)
    {
        return _given.GetValueOrDefault(option);
    }

    /// <summary>The option's value, which must pass <paramref name="isValid" />; null when it is not given.</summary>
    /// <param name="expected">What a valid value is, for the message: "a full path".</param>
    public string? Optional(string option, Func<string, bool> isValid, string expected)
    {
        var value = Optional(option);
        return value is null || isValid(value) ? value : throw BadValue(option, expected);
    }

    /// <summary>The value of an option that must be given.</summary>
    public string Required(string option)
    {
        return Optional(option) ?? throw Problem($"{option} is required.");
    }

    /// <summary>The value of an option that must be given and pass <paramref name="isValid" />.</summary>
    /// <param name="expected">What a valid value is, for the message: "a full path".</param>
    public string Required(string option, Func<string, bool> isValid, string expected)
    {
        var value = Required(option);
        return isValid(value) ? value : throw BadValue(option, expected);
    }

    /// <summary>The agent of --agent.</summary>
    /// <param name="fallback">The agent when --agent is not given; none: it must be given.</param>
    /// <param name="allowed">The agents the command takes; none: every agent.</param>
    public AgentKind Agent(AgentKind? fallback = null, IReadOnlyCollection<AgentKind>? allowed = null)
    {
        if (Optional(AgentOption) is not { } code)
            return fallback ?? throw Problem($"{AgentOption} is required.");

        var agents = allowed ?? AgentKinds.All;
        return AgentKinds.Parse(code) is { } agent && agents.Contains(agent)
            ? agent
            : throw BadValue(AgentOption, $"one of {string.Join("|", agents.Select(AgentKinds.Code))}");
    }

    /// <summary>The failure for an option whose value does not fit: "--to: '1.x' is not a version such as 2.1.3."</summary>
    /// <param name="expected">What a valid value is: "a version such as 2.1.3".</param>
    public CommandFailure BadValue(string option, string expected)
    {
        return Problem($"{option}: '{Optional(option)}' is not {expected}.");
    }

    /// <summary>
    ///     The option's value: the next argument, unless there is none or it is another name (no value of this CLI starts
    ///     with "--": paths are full, ids start with a letter or a digit).
    /// </summary>
    private static string TakeValue(string option, Queue<string> rest)
    {
        return rest.TryDequeue(out var value) && !value.StartsWith("--", StringComparison.Ordinal)
            ? value
            : throw Problem($"{option} needs a value.");
    }

    private static CommandFailure Problem(string message)
    {
        return new CommandFailure(message, ExitCodes.Usage);
    }
}
