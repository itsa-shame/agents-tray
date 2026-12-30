using AgentsToolkit.Cli.Commands;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Cli.Tests.Commands;

public class ArgumentsTests
{
    private static readonly string[] Options = ["--agent", "--install", "--to"];
    private static readonly string[] Flags = ["--sign-in"];

    [Fact]
    public void Reads_options_and_flags()
    {
        var arguments = Read("--agent", "codex", "--sign-in");

        Assert.Equal("codex", arguments.Optional("--agent"));
        Assert.True(arguments.Has("--sign-in"));
        Assert.False(arguments.Has("--to"));
        Assert.Null(arguments.Optional("--to"));
    }

    [Theory]
    [InlineData(new[] { "--nosuch" }, "Unexpected argument: --nosuch")]
    [InlineData(new[] { "codex" }, "Unexpected argument: codex")]
    [InlineData(new[] { "--agent" }, "--agent needs a value.")]
    [InlineData(new[] { "--agent", "--to", "2.1.3" }, "--agent needs a value.")]
    [InlineData(new[] { "--agent", "claude", "--agent", "codex" }, "--agent is given twice.")]
    [InlineData(new[] { "--sign-in", "--sign-in" }, "--sign-in is given twice.")]
    public void A_wrong_shape_is_named(string[] args, string message)
    {
        Assert.Equal(message, Fails(() => Read(args)));
    }

    [Fact]
    public void Required_names_a_missing_option()
    {
        Assert.Equal("--to is required.", Fails(() => Read().Required("--to")));
    }

    [Fact]
    public void A_value_that_fails_its_check_is_named_with_what_was_expected()
    {
        var arguments = Read("--install", "relative");

        Assert.Equal("--install: 'relative' is not a full path.",
            Fails(() => arguments.Required("--install", Path.IsPathFullyQualified, "a full path")));
        Assert.Equal("--install: 'relative' is not a full path.",
            Fails(() => arguments.Optional("--install", Path.IsPathFullyQualified, "a full path")));
    }

    [Fact]
    public void Optional_with_a_check_is_null_when_absent_and_the_value_when_valid()
    {
        var full = Path.GetFullPath("claude");

        Assert.Null(Read().Optional("--install", Path.IsPathFullyQualified, "a full path"));
        Assert.Equal(full, Read("--install", full).Optional("--install", Path.IsPathFullyQualified, "a full path"));
    }

    [Theory]
    [InlineData("claude", AgentKind.Claude)]
    [InlineData("codex", AgentKind.Codex)]
    [InlineData("antigravity", AgentKind.Antigravity)]
    [InlineData("agy", AgentKind.Antigravity)]
    public void Agent_takes_every_code(string code, AgentKind agent)
    {
        Assert.Equal(agent, Read("--agent", code).Agent());
    }

    [Fact]
    public void Agent_falls_back_when_absent_and_is_required_without_a_fallback()
    {
        Assert.Equal(AgentKind.Claude, Read().Agent(AgentKind.Claude));
        Assert.Equal("--agent is required.", Fails(() => Read().Agent()));
    }

    [Fact]
    public void An_agent_the_command_does_not_take_lists_the_ones_it_does()
    {
        var arguments = Read("--agent", "codex");

        Assert.Equal("--agent: 'codex' is not one of claude|antigravity.",
            Fails(() => arguments.Agent(AgentKind.Claude, [AgentKind.Claude, AgentKind.Antigravity])));
    }

    [Fact]
    public void An_unknown_agent_lists_every_agent()
    {
        Assert.Equal("--agent: 'gemini' is not one of claude|codex|antigravity.",
            Fails(() => Read("--agent", "gemini").Agent()));
    }

    [Fact]
    public void A_command_that_takes_a_value_on_its_own_gets_it_and_no_more()
    {
        var arguments = Arguments.Read(["root@203.0.113.10's password: "], Options, Flags, 1);

        Assert.Equal(["root@203.0.113.10's password: "], arguments.Positionals);
        Assert.Empty(Read().Positionals);
        Assert.Equal("Unexpected argument: two",
            Fails(() => Arguments.Read(["one", "two"], Options, Flags, 1)));
        Assert.Equal("Unexpected argument: --nosuch",
            Fails(() => Arguments.Read(["--nosuch"], Options, Flags, 1)));
    }

    [Fact]
    public void A_command_that_passes_hands_on_everything_after_the_mark_as_it_is()
    {
        var arguments = Arguments.Read(["--sign-in", "--", "-F", "config", "-t", "host", "--", "codex login"], Options,
            Flags, passes: true);

        Assert.True(arguments.Has("--sign-in"));
        Assert.Equal(["-F", "config", "-t", "host", "--", "codex login"], arguments.Passed);
        Assert.Empty(Read("--sign-in").Passed);
    }

    [Fact]
    public void The_mark_is_unexpected_where_the_command_passes_nothing_on()
    {
        Assert.Equal("Unexpected argument: --", Fails(() => Read("--", "-F", "config")));
    }

    private static Arguments Read(params string[] args)
    {
        return Arguments.Read(args, Options, Flags);
    }

    /// <summary>The message of the usage failure <paramref name="read" /> ends with.</summary>
    private static string Fails(Action read)
    {
        var failure = Assert.Throws<CommandFailure>(read);
        Assert.Equal(ExitCodes.Usage, failure.ExitCode);
        return failure.Message;
    }
}
