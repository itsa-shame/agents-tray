using AgentsToolkit.Backend.Memory;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Memory;

/// <summary>The backend's memory host over a store that is played: what the setting starts and stops, and what the clients are told.</summary>
public sealed class MemoryHostTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private static (MemoryHost Host, PlayedStore Store, ISettingsService Settings, List<MemoryInfo> Told) Make(
        bool enabled = false)
    {
        var state = new AppState(new AppPaths(Path.Combine(Path.GetTempPath(), "att-unused")),
            AppConfig.Defaults("/home/user") with { SharedMemory = enabled }, AccountsState.Initial(Now),
            new UnsavedSettingsStore());
        var settings = new SettingsService(state, NullLogger<SettingsService>.Instance);
        var store = new PlayedStore();
        var host = new MemoryHost(store, settings, TimeSpan.Zero, NullLogger<MemoryHost>.Instance);
        var told = new List<MemoryInfo>();
        host.Changed += (_, info) =>
        {
            lock (told) told.Add(info);
        };
        return (host, store, settings, told);
    }

    [Fact]
    public async Task Off_at_first_and_nothing_is_started_until_it_is_enabled()
    {
        var (host, store, _, _) = Make();

        host.Start();
        await host.Idle.WaitAsync(Limit);

        Assert.Equal(MemoryState.Off, host.Info.State);
        Assert.False(host.Info.Enabled);
        Assert.Equal(0, store.Installs);
        Assert.Equal(0, store.Starts);
    }

    [Fact]
    public async Task Enabling_saves_the_setting_downloads_starts_and_tells_the_clients_each_step()
    {
        var (host, store, settings, told) = Make();
        store.DownloadSteps = [(10, 40), (40, 40)];

        var answer = host.SetEnabled(true);
        await host.Idle.WaitAsync(Limit);

        Assert.True(answer.Enabled);
        Assert.True(settings.Config.SharedMemory);
        Assert.Equal(MemoryState.Running, host.Info.State);
        Assert.Equal("http://127.0.0.1:50123", host.Info.Url);
        Assert.True(host.Info.Installed);
        List<MemoryInfo> seen;
        lock (told) seen = [.. told];
        Assert.Contains(seen, info => info is { State: MemoryState.Downloading, DownloadedBytes: 10, DownloadBytes: 40 });
        Assert.Contains(seen, info => info.State == MemoryState.Starting);
        Assert.Equal(MemoryState.Running, seen[^1].State);
        Assert.All(seen, info => Assert.Null(info.DataBytes));
    }

    [Fact]
    public async Task An_enabled_store_starts_with_the_first_client_and_an_installed_one_is_not_downloaded()
    {
        var (host, store, _, told) = Make(true);
        store.IsInstalled = true;

        host.Start();
        host.Start();
        await host.Idle.WaitAsync(Limit);

        Assert.Equal(MemoryState.Running, host.Info.State);
        Assert.Equal(0, store.Installs);
        Assert.Equal(1, store.Starts);
        lock (told) Assert.DoesNotContain(told, info => info.State == MemoryState.Downloading);
    }

    [Fact]
    public async Task A_failure_is_told_with_its_problem_and_the_stores_words()
    {
        var (host, store, _, _) = Make();
        store.InstallFailure = new MemoryException(MemoryProblem.HashMismatch, "the archive is not the pinned one");

        host.SetEnabled(true);
        await host.Idle.WaitAsync(Limit);

        Assert.Equal(MemoryState.Failed, host.Info.State);
        Assert.Equal(MemoryProblem.HashMismatch, host.Info.Problem);
        Assert.Equal("the archive is not the pinned one", host.Info.Error);
        Assert.True(host.Info.Enabled);
        Assert.Null(host.Info.Url);
    }

    [Fact]
    public async Task Disabling_stops_the_store_keeps_its_build_and_clears_a_failure()
    {
        var (host, store, settings, _) = Make();
        host.SetEnabled(true);
        await host.Idle.WaitAsync(Limit);

        var answer = host.SetEnabled(false);
        await host.Idle.WaitAsync(Limit);

        Assert.Equal(MemoryState.Off, answer.State);
        Assert.False(settings.Config.SharedMemory);
        Assert.False(store.Running);
        Assert.True(host.Info.Installed);
        Assert.Null(host.Info.Problem);
    }

    [Fact]
    public async Task Cleaning_stops_the_store_empties_it_and_starts_it_again_once()
    {
        var (host, store, _, told) = Make();
        host.SetEnabled(true);
        await host.Idle.WaitAsync(Limit);
        var forgotten = 0;

        var answer = await host.ClearAsync(() => forgotten++).WaitAsync(Limit);
        await host.Idle.WaitAsync(Limit);

        Assert.Equal(MemoryState.Running, answer.State);
        Assert.Equal((1, 1), (store.Clears, forgotten));
        Assert.True(store.Running);
        // Started once for the setting and once after the clean: the store's own end started nothing more.
        Assert.Equal(2, store.Starts);
        lock (told) Assert.DoesNotContain(told, info => info.State == MemoryState.Failed);
    }

    [Fact]
    public async Task A_disabled_store_is_cleaned_and_stays_off()
    {
        var (host, store, _, _) = Make();
        store.IsInstalled = true;
        var forgotten = 0;

        var answer = await host.ClearAsync(() => forgotten++).WaitAsync(Limit);

        Assert.Equal(MemoryState.Off, answer.State);
        Assert.Equal((1, 1, 0), (store.Clears, forgotten, store.Starts));
    }

    [Fact]
    public async Task A_clean_that_fails_tells_why_and_leaves_the_store_running_with_what_it_held()
    {
        var (host, store, _, _) = Make();
        host.SetEnabled(true);
        await host.Idle.WaitAsync(Limit);
        store.ClearFailure = new MemoryException(MemoryProblem.Setup, "The store's data was not removed: in use");
        var forgotten = 0;

        var error = await Assert.ThrowsAsync<MemoryException>(() => host.ClearAsync(() => forgotten++).WaitAsync(Limit));
        await host.Idle.WaitAsync(Limit);

        Assert.Contains("in use", error.Message, StringComparison.Ordinal);
        Assert.Equal((0, 0), (store.Clears, forgotten));
        Assert.Equal(MemoryState.Running, host.Info.State);
        Assert.True(store.Running);
    }

    [Fact]
    public async Task A_store_that_ends_by_itself_is_started_again_a_few_times_then_left_failed()
    {
        var (host, store, _, _) = Make();
        host.SetEnabled(true);
        await host.Idle.WaitAsync(Limit);

        store.End();
        await host.Idle.WaitAsync(Limit);
        Assert.Equal(MemoryState.Running, host.Info.State);
        Assert.Equal(2, store.Starts);

        store.StartFailure = new MemoryException(MemoryProblem.Start, "The store does not answer.");
        store.End();
        await host.Idle.WaitAsync(Limit);

        Assert.Equal(MemoryState.Failed, host.Info.State);
        Assert.Equal(MemoryProblem.Start, host.Info.Problem);
        Assert.InRange(store.Starts, 3, 2 + MemoryHost.MaxRestarts);
    }

    [Fact]
    public async Task The_subscriptions_folders_are_reconciled_at_the_first_client_and_once_the_build_is_in_place()
    {
        var state = new AppState(new AppPaths(Path.Combine(Path.GetTempPath(), "att-unused")),
            AppConfig.Defaults("/home/user"), AccountsState.Initial(Now), new UnsavedSettingsStore());
        var store = new PlayedStore();
        var connections = new CountedConnections(() => store.Installed);
        var host = new MemoryHost(store, new SettingsService(state, NullLogger<SettingsService>.Instance), TimeSpan.Zero,
            NullLogger<MemoryHost>.Instance, connections);

        host.Start();
        host.Start();
        for (var i = 0; i < 100 && connections.Reconciles.Count == 0; i++) await Task.Delay(20);
        Assert.Equal(1, connections.Watches);
        Assert.Equal([false], connections.Reconciles);

        host.SetEnabled(true);
        await host.Idle.WaitAsync(Limit);

        Assert.Equal([false, true], connections.Reconciles);
        Assert.Equal(MemoryState.Running, host.Info.State);
    }

    [Fact]
    public void Measuring_adds_the_data_folders_size()
    {
        var (host, _, _, _) = Make();

        Assert.Equal(1234, host.Measure().DataBytes);
        Assert.Null(host.Info.DataBytes);
    }

    [Fact]
    public async Task The_api_without_a_host_answers_off_and_refuses_enabling()
    {
        var api = new MemoryApi(null);

        var info = await api.InfoAsync();
        var refused = await Assert.ThrowsAsync<BackendException>(() => api.SetEnabledAsync(true));

        Assert.Equal(MemoryState.Off, info.State);
        Assert.NotEmpty(info.Version);
        Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
    }

    /// <summary>Counts what the host asks of the folders, with whether the build was in place at each reconcile.</summary>
    private sealed class CountedConnections(Func<bool> installed) : IMemoryConnections
    {
        public int Watches { get; private set; }

        public List<bool> Reconciles { get; } = [];

        public IReadOnlyList<MemoryConnectionResult> Reconcile()
        {
            lock (Reconciles) Reconciles.Add(installed());
            return [];
        }

        public void Watch()
        {
            Watches++;
        }
    }

    /// <summary>A store that installs and starts at once, or fails as told.</summary>
    private sealed class PlayedStore : IMemoryStore
    {
        public string Version => "9.9.9";

        public bool Installed => IsInstalled;

        public bool Running { get; private set; }

        public string Executable => "/data/memory/9.9.9/ai-memory";

        public string DataFolder => "/data/memory/data";

        public int? Port => Running ? 50123 : null;

        public bool IsInstalled { get; set; }

        public int Installs { get; private set; }

        public int Starts { get; private set; }

        public IReadOnlyList<(long Bytes, long Total)> DownloadSteps { get; set; } = [];

        public MemoryException? InstallFailure { get; set; }

        public MemoryException? StartFailure { get; set; }

        public event EventHandler? Exited;

        public void Dispose()
        {
            Running = false;
        }

        public Task InstallAsync(Action<long, long> progress, CancellationToken cancel)
        {
            Installs++;
            if (InstallFailure is { } failure) return Task.FromException(failure);

            foreach (var (bytes, total) in DownloadSteps) progress(bytes, total);
            IsInstalled = true;
            return Task.CompletedTask;
        }

        public Task StartAsync(CancellationToken cancel)
        {
            Starts++;
            if (StartFailure is { } failure) return Task.FromException(failure);

            Running = true;
            return Task.CompletedTask;
        }

        public void Stop()
        {
            Running = false;
        }

        public int Clears { get; private set; }

        public MemoryException? ClearFailure { get; set; }

        public void Clear()
        {
            // As the real store: stopped first, its end told to whoever listens.
            var ran = Running;
            Running = false;
            if (ran) Exited?.Invoke(this, EventArgs.Empty);
            if (ClearFailure is { } failure) throw failure;

            Clears++;
        }

        public long? DataBytes()
        {
            return 1234;
        }

        public void End()
        {
            Running = false;
            Exited?.Invoke(this, EventArgs.Empty);
        }
    }
}
