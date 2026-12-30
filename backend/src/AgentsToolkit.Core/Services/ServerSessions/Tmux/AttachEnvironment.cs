namespace AgentsToolkit.Core.Services.ServerSessions.Tmux;

/// <summary>
///     What the tmux client of <c>attach</c> runs with, besides the login's variables: no <c>TMUX</c> (tmux refuses to
///     nest, and the tray's tmux is not the user's), and a UTF-8 locale when the login has none (Windows' ssh passes no
///     locale, and a slim server sets none): the server tmux starts takes its environment from this client, so the agents
///     inside get it too. <c>C.UTF-8</c> exists on every release the tray supports (S6).
/// </summary>
public static class AttachEnvironment
{
    public const string Utf8Locale = "C.UTF-8";

    private static readonly string[] LocaleVariables = ["LC_ALL", "LC_CTYPE", "LANG"];

    /// <summary>What a terminal whose description the server lacks is described as: every terminal the tray opens is one.</summary>
    public const string FallbackTerm = "xterm-256color";

    /// <summary>Where ncurses looks for terminal descriptions on Debian and Ubuntu (the user's own first).</summary>
    private static readonly string[] TerminfoRoots = ["~/.terminfo", "/etc/terminfo", "/lib/terminfo", "/usr/share/terminfo"];

    /// <summary>
    ///     The changes to the environment <paramref name="get" /> reads (a null value removes the variable); a
    ///     <c>TERM</c> the server has no description of (kitty's, Ghostty's) becomes <see cref="FallbackTerm" />, which tmux
    ///     can start on.
    /// </summary>
    /// <param name="hasFile">Whether a file exists (the terminfo look-up).</param>
    public static IReadOnlyDictionary<string, string?> Changes(Func<string, string?> get, Func<string, bool> hasFile)
    {
        var changes = new Dictionary<string, string?>(StringComparer.Ordinal) { ["TMUX"] = null, ["TMUX_PANE"] = null };
        if (get("TERM") is { Length: > 0 } term && !Described(term, get("HOME"), hasFile)) changes["TERM"] = FallbackTerm;
        if (HasUtf8Locale(get)) return changes;

        // LC_ALL and LC_CTYPE would win over LANG: a locale that is not UTF-8 there goes.
        foreach (var name in LocaleVariables.Where(name => !string.IsNullOrEmpty(get(name)))) changes[name] = null;
        changes["LANG"] = Utf8Locale;
        return changes;
    }

    /// <summary>A description of <paramref name="term" /> in one of the terminfo folders (by letter, or by hex digits).</summary>
    public static bool Described(string term, string? home, Func<string, bool> hasFile)
    {
        if (term.Contains('/') || term.Contains("..", StringComparison.Ordinal)) return false;

        var first = term[0];
        var hex = ((int)first).ToString("x2", System.Globalization.CultureInfo.InvariantCulture);
        return TerminfoRoots
            .Select(root => root.StartsWith('~') ? home is null ? null : home + root[1..] : root)
            .OfType<string>()
            .Any(root => hasFile($"{root}/{first}/{term}") || hasFile($"{root}/{hex}/{term}"));
    }

    /// <summary>The locale in force (the first of LC_ALL, LC_CTYPE, LANG that is set) names UTF-8.</summary>
    public static bool HasUtf8Locale(Func<string, string?> get)
    {
        var locale = LocaleVariables.Select(get).FirstOrDefault(value => !string.IsNullOrEmpty(value));
        return locale is not null && (locale.Contains("UTF-8", StringComparison.OrdinalIgnoreCase) ||
                                      locale.Contains("utf8", StringComparison.OrdinalIgnoreCase));
    }
}
