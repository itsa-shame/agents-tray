using AgentsToolkit.Core.Services.ServerSessions.Tmux;

namespace AgentsToolkit.Core.Tests.Services.ServerSessions;

public sealed class StyledUnderlinesTests
{
    [Fact]
    public void Windows_Terminal_and_a_vte_terminal_draw_them()
    {
        Assert.True(Drawn(("WT_SESSION", "11111111-2222-4333-8444-555555555555")));
        Assert.True(Drawn(("VTE_VERSION", "8400")));
        Assert.True(Drawn(("VTE_VERSION", "5200")));
    }

    [Fact]
    public void An_older_vte_and_a_terminal_without_a_mark_do_not()
    {
        Assert.False(Drawn(("VTE_VERSION", "5003")));
        Assert.False(Drawn(("VTE_VERSION", "not a number")));
        Assert.False(Drawn(("WT_SESSION", "")));
        Assert.False(Drawn(("TERM", "xterm-256color"), ("COLORTERM", "truecolor")));
    }

    [Theory]
    [InlineData("TERM_PROGRAM", "Apple_Terminal")]
    [InlineData("TERM_PROGRAM", "vscode")]
    [InlineData("TERMINAL_EMULATOR", "JetBrains-JediTerm")]
    public void A_terminal_that_names_itself_is_that_terminal_whatever_it_inherited(string name, string value)
    {
        Assert.False(Drawn((name, value)));
        Assert.False(Drawn((name, value), ("WT_SESSION", "11111111-2222-4333-8444-555555555555")));
        Assert.False(Drawn((name, value), ("VTE_VERSION", "8400")));
    }

    private static bool Drawn(params (string Name, string Value)[] variables)
    {
        var environment = variables.ToDictionary(variable => variable.Name, variable => variable.Value);
        return StyledUnderlines.Drawn(name => environment.GetValueOrDefault(name));
    }
}
