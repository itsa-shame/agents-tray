using System.Text;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Tests.Services.StatusLine;

/// <summary>The status line saves what it can and never throws: a failure here must not disturb the agent's session.</summary>
public sealed class StatusLineServiceTests : IDisposable
{
    private const string SessionId = "11111111-2222-4333-8444-555555555555";

    private const string ClaudeInput =
        $$$"""{"session_id":"{{{SessionId}}}","model":{"id":"claude-test-model"},"context_window":{"used_percentage":42,"context_window_size":200000}}""";

    private readonly TempDir _dir = new();
    private readonly ListLogger<StatusLineServiceTests> _logger = new();
    private readonly AppPaths _paths;
    private readonly StatusLineService _service;

    public StatusLineServiceTests()
    {
        _paths = new AppPaths(_dir.Path);
        _service = new StatusLineService(AgentsService.Default(), _paths);
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void Only_claude_and_antigravity_have_a_status_line()
    {
        Assert.Equal([AgentKind.Claude, AgentKind.Antigravity], _service.Agents);
        Assert.Throws<ArgumentException>(() =>
            _service.FileOf(AgentKind.Codex, new TrayCli(HostOs.Linux, "/usr/local/bin/agents-toolkit-cli")));
    }

    [Fact]
    public void Saves_the_Claude_record()
    {
        _service.Save(AgentKind.Claude, Input(ClaudeInput), _logger);

        Assert.True(File.Exists(Path.Combine(_paths.StatusDir, SessionId + ".json")));
        Assert.Empty(_logger.Lines);
    }

    [Fact]
    public void Input_that_is_not_JSON_is_logged_and_nothing_is_saved()
    {
        _service.Save(AgentKind.Claude, Input("{ not json"), _logger);

        Assert.False(Directory.Exists(_paths.StatusDir));
        var line = Assert.Single(_logger.Lines);
        Assert.Equal(LogLevel.Error, line.Level);
        Assert.Equal("The Claude Code status-line input (10 chars) is not JSON or has no usable session_id", line.Text);
    }

    [Fact]
    public void Input_over_1_MB_is_logged_and_nothing_is_saved()
    {
        _service.Save(AgentKind.Claude, Input(new string(' ', (1 << 20) + 1)), _logger);

        Assert.False(Directory.Exists(_paths.StatusDir));
        var line = Assert.Single(_logger.Lines);
        Assert.Equal("Could not save the Claude Code status-line record", line.Text);
        Assert.IsType<ArgumentException>(line.Error);
    }

    [Fact]
    public void Antigravity_input_that_is_not_JSON_is_logged_and_nothing_is_saved()
    {
        _service.Save(AgentKind.Antigravity, Input("{ not json"), _logger);

        Assert.False(Directory.Exists(_paths.AntigravityDir));
        Assert.Equal(
            "The Antigravity status-line input (10 chars) is not JSON or has no conversation, process or folder",
            Assert.Single(_logger.Lines).Text);
    }

    private static MemoryStream Input(string text)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(text));
    }
}