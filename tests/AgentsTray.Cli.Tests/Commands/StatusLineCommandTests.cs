using System.Text;
using AgentsTray.Cli.Commands;
using AgentsTray.Core.Paths;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Cli.Tests.Commands;

/// <summary>The status line saves what it can and never throws: a failure here must not disturb the agent's session.</summary>
public sealed class StatusLineCommandTests : IDisposable
{
    private const string SessionId = "11111111-2222-4333-8444-555555555555";

    private const string ClaudeInput =
        $$$"""{"session_id":"{{{SessionId}}}","model":{"id":"claude-test-model"},"context_window":{"used_percentage":42,"context_window_size":200000}}""";

    private readonly TempDir _dir = new();
    private readonly ListLogger _logger = new();
    private readonly AppPaths _paths;
    private readonly StatusLineCommand _command;

    public StatusLineCommandTests()
    {
        _paths = new AppPaths(_dir.Path);
        _command = new StatusLineCommand(_paths);
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void Saves_the_Claude_record()
    {
        _command.SaveClaude(Input(ClaudeInput), _logger);

        Assert.True(File.Exists(Path.Combine(_paths.StatusDir, SessionId + ".json")));
        Assert.Empty(_logger.Lines);
    }

    [Fact]
    public void Input_that_is_not_JSON_is_logged_and_nothing_is_saved()
    {
        _command.SaveClaude(Input("{ not json"), _logger);

        Assert.False(Directory.Exists(_paths.StatusDir));
        Assert.Equal(
            new[] { "The Claude Code status-line input (10 chars) is not JSON or has no usable session_id" },
            _logger.At(LogLevel.Error));
    }

    [Fact]
    public void Input_over_1_MB_is_logged_and_nothing_is_saved()
    {
        _command.SaveClaude(Input(new string(' ', (1 << 20) + 1)), _logger);

        Assert.False(Directory.Exists(_paths.StatusDir));
        var line = Assert.Single(_logger.Lines);
        Assert.Equal("Could not save the Claude Code status-line record", line.Text);
        Assert.IsType<ArgumentException>(line.Error);
    }

    [Fact]
    public void Antigravity_input_that_is_not_JSON_is_logged_and_nothing_is_saved()
    {
        _command.SaveAntigravity(Input("{ not json"), _logger);

        Assert.False(Directory.Exists(_paths.AntigravityDir));
        Assert.Equal(
            new[]
            {
                "The Antigravity status-line input (10 chars) is not JSON or has no conversation, process or folder"
            },
            _logger.At(LogLevel.Error));
    }

    private static MemoryStream Input(string text)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(text));
    }
}
