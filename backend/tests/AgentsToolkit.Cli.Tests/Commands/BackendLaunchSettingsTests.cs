using AgentsToolkit.Cli.Commands;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Tests.Commands;

/// <summary>run's question to the backend: an answer when one runs and answers well, else the database, said why.</summary>
public sealed class BackendLaunchSettingsTests : IDisposable
{
    private static readonly LaunchQuery Query = new(AgentKind.Codex, "work", null);

    private static readonly LaunchSettings Settings = new(new AgentVersionPref(null, null),
        new Account("work", "Work", false, DateTimeOffset.UnixEpoch), null);

    /// <summary>
    ///     Time for a backend that answers: an answer comes at once, but a busy machine (a CI runner running the other
    ///     tests) can take longer than run's own second for the first connection.
    /// </summary>
    private static readonly TimeSpan Answers = TimeSpan.FromSeconds(30);

    /// <summary>Time for a backend that never answers: short, the test waits all of it.</summary>
    private static readonly TimeSpan Silence = TimeSpan.FromMilliseconds(300);

    private readonly TempDir _data = new();

    public void Dispose()
    {
        _data.Dispose();
    }

    [Fact]
    public async Task Without_a_backend_the_cli_reads_the_database_at_once_and_quietly()
    {
        var logger = new ListLogger();
        var started = DateTime.UtcNow;

        Assert.Null(await BackendLaunchSettings.AskAsync(BackendDir(), Query, logger));

        Assert.True(DateTime.UtcNow - started < BackendLaunchSettings.AnswerTimeout);
        Assert.Empty(logger.At(LogLevel.Warning));
    }

    [Fact]
    public async Task A_running_backend_s_answer_is_used()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, Settings);
        var logger = new ListLogger();

        var settings = await BackendLaunchSettings.AskAsync(BackendDir(), Query, logger, Answers);

        Assert.Equal(Settings, settings);
        Assert.Equal([Query], backend.Queries);
        Assert.Empty(logger.Lines);
    }

    [Fact]
    public async Task A_backend_that_never_answers_is_given_up_on_after_the_timeout()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, Settings, silent: true);
        var logger = new ListLogger();

        Assert.Null(await BackendLaunchSettings.AskAsync(BackendDir(), Query, logger, Silence));

        Assert.Contains("did not answer within 0.3 s", Assert.Single(logger.At(LogLevel.Warning)));
    }

    [Fact]
    public async Task An_answer_that_is_not_usable_is_reported_and_dropped()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, null, rawAnswer: "{\"status\": \"ok\"}");
        var logger = new ListLogger();

        Assert.Null(await BackendLaunchSettings.AskAsync(BackendDir(), Query, logger, Answers));

        Assert.Contains("not usable (the install)", Assert.Single(logger.At(LogLevel.Warning)));
    }

    [Fact]
    public async Task A_backend_whose_state_is_not_the_saved_one_sends_the_cli_to_the_database_quietly()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, null);
        var logger = new ListLogger();

        Assert.Null(await BackendLaunchSettings.AskAsync(BackendDir(), Query, logger, Answers));

        Assert.Empty(logger.At(LogLevel.Warning));
    }

    private string BackendDir()
    {
        return Path.Combine(_data.Path, BackendProtocol.InstanceFolder);
    }
}
