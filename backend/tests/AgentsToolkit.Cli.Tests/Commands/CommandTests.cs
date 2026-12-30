using AgentsToolkit.Cli.Commands;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Tests.Commands;

[Collection(ConsoleCollection.Name)]
public class CommandTests
{
    private const string PressEnter = "Press Enter to close this window.";

    [Fact]
    public async Task Returns_the_command_s_own_code()
    {
        var logger = new ListLogger();

        var code = await new TestCommand(CommandWindow.Lines, _ => 7).RunAsync([], logger);

        Assert.Equal(7, code);
        Assert.Empty(logger.At(LogLevel.Error));
    }

    [Fact]
    public async Task A_failure_is_logged_as_an_error_with_its_cause_and_ends_with_its_code()
    {
        var logger = new ListLogger();
        var cause = new IOException("disk gone");

        var code = await new TestCommand(CommandWindow.Lines,
            _ => throw new CommandFailure("Could not do it: disk gone", ExitCodes.Failed, cause)).RunAsync([], logger);

        Assert.Equal(ExitCodes.Failed, code);
        var line = Assert.Single(logger.Lines, line => line.Level == LogLevel.Error);
        Assert.Equal("Could not do it: disk gone", line.Text);
        Assert.Same(cause, line.Error);
    }

    [Fact]
    public async Task A_bad_argument_ends_with_the_usage_code_before_the_command_runs()
    {
        var logger = new ListLogger();
        var ran = false;

        var code = await new TestCommand(CommandWindow.Lines, _ =>
        {
            ran = true;
            return 0;
        }).RunAsync(["--nosuch"], logger);

        Assert.Equal(ExitCodes.Usage, code);
        Assert.False(ran);
        Assert.Equal(new[] { "Unexpected argument: --nosuch" }, logger.At(LogLevel.Error));
    }

    /// <param name="window">A <see cref="CommandWindow" /> by name: the type is internal to the CLI.</param>
    [Theory]
    [InlineData(nameof(CommandWindow.ToolWindow), false, true)]
    [InlineData(nameof(CommandWindow.ToolWindow), true, true)]
    [InlineData(nameof(CommandWindow.AgentTab), false, false)]
    [InlineData(nameof(CommandWindow.AgentTab), true, true)]
    [InlineData(nameof(CommandWindow.Lines), true, false)]
    [InlineData(nameof(CommandWindow.None), true, false)]
    public async Task Waits_for_Enter_where_the_window_asks_for_it(string window, bool fails, bool waits)
    {
        var logger = new ListLogger();
        var input = new StringReader("\n");
        var original = Console.In;
        Console.SetIn(input);
        try
        {
            await new TestCommand(Enum.Parse<CommandWindow>(window), _ => fails ? throw new CommandFailure("failed") : 0)
                .RunAsync([], logger);
        }
        finally
        {
            Console.SetIn(original);
        }

        Assert.Equal(waits, logger.At(LogLevel.Information).Contains(PressEnter));
        // The line was read only when the command waited for it.
        Assert.Equal(waits, input.Peek() == -1);
    }

    private sealed class TestCommand(CommandWindow window, Func<Arguments, int> body) : Command
    {
        public override string Name => "test";

        public override string Usage => "test";

        public override CommandWindow Window => window;

        protected override IReadOnlyCollection<string> Options => ["--value"];

        protected override Task<int> RunAsync(Arguments arguments, ILogger logger)
        {
            return Task.FromResult(body(arguments));
        }
    }
}
