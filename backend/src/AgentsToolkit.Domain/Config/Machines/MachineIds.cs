using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     The ids of the machines agents run on: this computer's well-known one, and a server's, made from its name when it
///     is added. An id names its machine on the wire (where an absent one is this computer), in the settings database
///     and in the tray's SSH configuration, so a server's id is checked strictly.
/// </summary>
public static partial class MachineIds
{
    /// <summary>This computer: always there, never stored.</summary>
    public const string Local = "local";

    /// <summary>The longest slug a server's id is made of before a "-2" suffix.</summary>
    private const int MaxSlugLength = 30;

    private const string Fallback = "server";

    /// <summary>Whether <paramref name="id" /> names this computer: <see cref="Local" />, or no id at all.</summary>
    public static bool IsLocal(string? id)
    {
        return id is null || id == Local;
    }

    /// <summary>
    ///     A server's id: lower-case letters, digits and dashes, starting with a letter or a digit, at most 40, never
    ///     <see cref="Local" />.
    /// </summary>
    public static bool IsServerId(string? id)
    {
        return id is not null && id != Local && ServerIdPattern().IsMatch(id);
    }

    /// <summary>
    ///     A new server's id made from its name ("server" when nothing is left of it), with "-2", "-3"… when it is among
    ///     <paramref name="takenIds" />; never <see cref="Local" />.
    /// </summary>
    public static string For(string name, IEnumerable<string> takenIds)
    {
        return Ids.UniqueSlug(name, Fallback, MaxSlugLength, takenIds.Append(Local));
    }

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9-]{0,39}\z")]
    private static partial Regex ServerIdPattern();
}
