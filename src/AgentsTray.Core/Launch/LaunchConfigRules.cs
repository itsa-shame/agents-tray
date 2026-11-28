using System.Text.RegularExpressions;
using AgentsTray.Core.Agents;

namespace AgentsTray.Core.Launch;

/// <summary>What is wrong with a part of a configuration.</summary>
public enum LaunchProblemKind
{
    NameEmpty,
    NameTaken,
    FlagInvalid,
    FlagReserved,
    ValueMissing,
    ValueNotTaken,
    ValueNotAChoice,
    ValueUnsafe,
    VariableInvalid,
    VariableReserved,
    VariableUnsafe,
}

/// <summary>A problem and where it is: the name, the flag at <see cref="Index"/>, or the variable at it.</summary>
public sealed record LaunchProblem(LaunchProblemKind Kind, int Index, string Subject);

/// <summary>
/// The checks a configuration passes before the tray uses it, and how it becomes the agent's command line: each flag
/// as its own argument, its value as the next one (every agent here reads <c>--flag value</c>). Values may not hold the
/// characters <c>cmd.exe</c> would read itself when an npm <c>.cmd</c> launcher re-parses the line (<c>"&amp;|&lt;&gt;^%!</c>),
/// nor control characters; a flag the tray sets itself (resume, the folder, print mode) is refused.
/// </summary>
public static partial class LaunchConfigRules
{
    public const int MaxNameLength = 40;
    public const int MaxValueLength = 1024;

    private const string ShellCharacters = "\"&|<>^%!";

    public static IReadOnlyList<LaunchProblem> Check(AgentKind agent, LaunchConfig config, IEnumerable<LaunchConfig> others)
    {
        var problems = new List<LaunchProblem>();
        var name = config.Name.Trim();
        if (name.Length == 0)
        {
            problems.Add(new LaunchProblem(LaunchProblemKind.NameEmpty, -1, ""));
        }
        else if (others.Any(other => other.Id != config.Id && string.Equals(other.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)))
        {
            problems.Add(new LaunchProblem(LaunchProblemKind.NameTaken, -1, name));
        }

        for (var i = 0; i < config.Arguments.Count; i++)
        {
            if (CheckArgument(agent, config.Arguments[i]) is { } kind)
            {
                problems.Add(new LaunchProblem(kind, i, config.Arguments[i].Flag));
            }
        }

        for (var i = 0; i < config.Environment.Count; i++)
        {
            if (CheckVariable(config.Environment[i]) is { } kind)
            {
                problems.Add(new LaunchProblem(kind, i, config.Environment[i].Name));
            }
        }

        return problems;
    }

    /// <summary>
    /// The configuration's flags as command-line arguments, in order: a value as the next argument, or joined with
    /// <c>=</c> for a flag whose value is optional (a separate one could be read as the next argument).
    /// </summary>
    public static IReadOnlyList<string> Arguments(AgentKind agent, LaunchConfig config) =>
        config.Arguments.SelectMany(argument => !argument.HasValue
            ? new[] { argument.Flag }
            : KnownFlags.Find(agent, argument.Flag)?.Kind == FlagKind.Optional
                ? [$"{argument.Flag}={argument.Value!.Trim()}"]
                : [argument.Flag, argument.Value!.Trim()]).ToList();

    /// <summary>The configuration's variables for the agent's process.</summary>
    public static IReadOnlyDictionary<string, string?> Environment(LaunchConfig config) =>
        config.Environment.GroupBy(variable => variable.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => (string?)group.Last().Value, StringComparer.OrdinalIgnoreCase);

    /// <summary>The command line a configuration adds, as the page shows it (values with spaces in quotes).</summary>
    public static string Preview(AgentKind agent, LaunchConfig config) =>
        string.Join(' ', new[] { AgentLocator.CommandName(agent) }.Concat(Arguments(agent, config).Select(part => part.Contains(' ') ? $"\"{part}\"" : part)));

    private static LaunchProblemKind? CheckArgument(AgentKind agent, LaunchArgument argument)
    {
        if (!FlagPattern().IsMatch(argument.Flag))
        {
            return LaunchProblemKind.FlagInvalid;
        }

        if (KnownFlags.IsReservedFlag(agent, argument.Flag))
        {
            return LaunchProblemKind.FlagReserved;
        }

        var spec = KnownFlags.Find(agent, argument.Flag);
        var value = argument.Value?.Trim() ?? "";
        return spec?.Kind switch
        {
            FlagKind.Switch when value.Length > 0 => LaunchProblemKind.ValueNotTaken,
            FlagKind.Value or FlagKind.Choice when value.Length == 0 => LaunchProblemKind.ValueMissing,
            FlagKind.Choice when !spec.Choices.Contains(value) => LaunchProblemKind.ValueNotAChoice,
            _ when !IsSafe(value, forCommandLine: true) => LaunchProblemKind.ValueUnsafe,
            _ => null,
        };
    }

    private static LaunchProblemKind? CheckVariable(EnvVariable variable)
    {
        if (!VariablePattern().IsMatch(variable.Name))
        {
            return LaunchProblemKind.VariableInvalid;
        }

        if (KnownFlags.IsReservedVariable(variable.Name))
        {
            return LaunchProblemKind.VariableReserved;
        }

        return IsSafe(variable.Value, forCommandLine: false) ? null : LaunchProblemKind.VariableUnsafe;
    }

    private static bool IsSafe(string value, bool forCommandLine) =>
        value.Length <= MaxValueLength && !value.Any(char.IsControl) && (!forCommandLine || value.IndexOfAny(ShellCharacters.ToCharArray()) < 0);

    [GeneratedRegex("^--?[A-Za-z0-9][A-Za-z0-9_-]*$")]
    private static partial Regex FlagPattern();

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]{0,63}$")]
    private static partial Regex VariablePattern();
}
