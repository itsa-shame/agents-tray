using AgentsToolkit.Core.Services.ServerSessions.Tmux;

namespace AgentsToolkit.Core.Tests.Services.ServerSessions;

public sealed class AttachEnvironmentTests
{
    private const string Home = "/home/agents-toolkit";

    private static readonly Func<string, bool> Described = file => file == "/usr/share/terminfo/x/xterm-256color";

    [Fact]
    public void Tmux_never_nests_in_another_tmux()
    {
        var changes = AttachEnvironment.Changes(Of(("TMUX", "/tmp/tmux-1000/default,1,0"), ("LANG", "C.UTF-8")),
            Described);

        Assert.True(changes.ContainsKey("TMUX"));
        Assert.Null(changes["TMUX"]);
        Assert.Null(changes["TMUX_PANE"]);
        Assert.False(changes.ContainsKey("LANG"));
    }

    [Fact]
    public void A_login_without_a_utf8_locale_gets_c_utf8_and_loses_what_would_win_over_it()
    {
        var none = AttachEnvironment.Changes(Of(), Described);
        var posix = AttachEnvironment.Changes(Of(("LC_ALL", "C"), ("LANG", "en_US.UTF-8")), Described);

        Assert.Equal(AttachEnvironment.Utf8Locale, none["LANG"]);
        Assert.Equal(AttachEnvironment.Utf8Locale, posix["LANG"]);
        Assert.True(posix.ContainsKey("LC_ALL"));
        Assert.Null(posix["LC_ALL"]);
    }

    [Theory]
    [InlineData("C.UTF-8", true)]
    [InlineData("en_US.utf8", true)]
    [InlineData("POSIX", false)]
    public void A_locale_counts_as_utf8_by_its_name(string lang, bool utf8)
    {
        Assert.Equal(utf8, AttachEnvironment.HasUtf8Locale(Of(("LANG", lang))));
    }

    [Fact]
    public void A_terminal_the_server_has_no_description_of_is_described_as_xterm_256color()
    {
        var known = AttachEnvironment.Changes(Of(("TERM", "xterm-256color"), ("HOME", Home), ("LANG", "C.UTF-8")),
            Described);
        var unknown = AttachEnvironment.Changes(Of(("TERM", "xterm-ghostty"), ("HOME", Home), ("LANG", "C.UTF-8")),
            Described);

        Assert.False(known.ContainsKey("TERM"));
        Assert.Equal(AttachEnvironment.FallbackTerm, unknown["TERM"]);
    }

    [Fact]
    public void A_description_is_found_by_letter_or_by_hex_and_in_the_user_s_own_folder()
    {
        Assert.True(AttachEnvironment.Described("kitty", Home, file => file == "/lib/terminfo/6b/kitty"));
        Assert.True(AttachEnvironment.Described("foot", Home, file => file == Home + "/.terminfo/f/foot"));
        Assert.False(AttachEnvironment.Described("../x", Home, _ => true));
    }

    private static Func<string, string?> Of(params (string Name, string Value)[] variables)
    {
        return name => variables.FirstOrDefault(variable => variable.Name == name).Value;
    }
}
