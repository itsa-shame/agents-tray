using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain.Machines;

/// <summary>The ids a client gives a run (<c>machines.setUp</c>, <c>update</c>, <c>clean</c>) and the backend's session ids.</summary>
public static partial class RunIds
{
    /// <summary>A run's id: letters, digits, <c>_</c> and <c>-</c>, 1 to 64.</summary>
    public static bool IsRunId([NotNullWhen(true)] string? id)
    {
        return id is not null && RunPattern().IsMatch(id);
    }

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{1,64}\z")]
    private static partial Regex RunPattern();
}
