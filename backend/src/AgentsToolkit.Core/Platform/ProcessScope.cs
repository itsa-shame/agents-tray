namespace AgentsToolkit.Core.Platform;

/// <summary>
///     Which processes count as the user's agents: those whose environment has <see cref="Variable" /> set to
///     <see cref="Value" /> (a sandbox's agents inherit it from the app that started them; agents running elsewhere on the
///     machine do not).
/// </summary>
public sealed record ProcessScope(string Variable, string Value)
{
    public bool Includes(IReadOnlyDictionary<string, string>? variables)
    {
        return variables is not null && variables.TryGetValue(Variable, out var value) &&
               string.Equals(value, Value, StringComparison.Ordinal);
    }
}
