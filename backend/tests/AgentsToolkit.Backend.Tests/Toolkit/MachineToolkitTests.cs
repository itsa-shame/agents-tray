using AgentsToolkit.Backend.Tests.Machines;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.MachineHost.Local;
using AgentsToolkit.MachineHost.Remote;
using AgentsToolkit.MachineHost.Rpc;
using AgentsToolkit.Protocol;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Toolkit;

/// <summary>
///     A machine's toolkit part through a real local channel (docs/shared-toolkit/PLAN.md, K5): a Linux machine whose
///     folders a toolkit of another computer reads and writes.
/// </summary>
public sealed class MachineToolkitTests : IAsyncLifetime
{
    private const string Socket = "toolkit.sock";
    private const string Review = "---\nname: review\ndescription: Проверяет изменения\n---\n\nПрочитай дифф.\n";

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "at-mtk-" + Guid.NewGuid().ToString("N")[..8]);
    private RemoteMachineHost _remote = null!;
    private MachineServer _server = null!;
    private Task _serving = Task.CompletedTask;
    private ISettingsService _settings = null!;

    public async Task InitializeAsync()
    {
        var home = Path.Combine(_folder, "home");
        var state = new AppState(new AppPaths(Path.Combine(home, "data")), AppConfig.Defaults(home),
            AccountsState.Initial(Now), new UnsavedSettingsStore());
        var agents = AgentsService.For(AgentMachine.Current(), ClaudePaths.Resolve(null, home),
            new CodexPaths(Path.Combine(home, ".codex")), AntigravityPaths.For(home));
        _settings = new SettingsService(state, NullLogger<SettingsService>.Instance);
        var backend = FakeServers.Demo();
        var local = (LocalMachineHost)backend.LocalMachine with
        {
            Toolkit = new LocalMachineToolkit(state, agents, _settings, HostOs.Linux)
        };
        Write(home, ".codex/skills/review/SKILL.md", Review);
        _server = new MachineServer(local, backend.Runners, backend.RunnerActions,
            LocalTransports.For(_folder, Socket).Listen(), NullLogger<MachineServer>.Instance);
        _serving = _server.RunAsync();
        _remote = await RemoteMachineHost.ConnectAsync(LocalTransports.For(_folder, Socket).Connect()
                                                        ?? throw new IOException("The machine does not listen."));
    }

    public async Task DisposeAsync()
    {
        await _remote.DisposeAsync();
        await _server.DisposeAsync();
        await _serving;
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task A_folder_is_listed_read_and_written_through_the_channel_with_the_machine_s_os()
    {
        var folders = await _remote.Toolkit.FoldersAsync(CancellationToken.None);
        var snapshot = ToolkitWire.Of("build/codex", await _remote.Toolkit.ReadAsync("codex", CancellationToken.None));
        var rule = Value(new PortableRule("style", "Пиши коротко.\n", []));
        var windows = Value(new PortableServer("win", PortableServerKind.Stdio) { Command = @"C:\Tools\srv.exe" });
        var outcomes = await _remote.Toolkit.ApplyAsync("codex", [ToolkitWire.Of(rule), ToolkitWire.Of(windows)], [], [],
            "20261217-120000", CancellationToken.None);

        Assert.Equal(["codex"], folders);
        var skill = Assert.IsType<PortableSkill>(Assert.Single(snapshot.Entries).Value.Item);
        Assert.Equal(Review, skill.ManifestText);
        Assert.Equal(ToolkitApplyResult.Written, outcomes[0].Result);
        Assert.Equal(NotHereReason.OtherOs, outcomes[1].NotHere);
        Assert.Contains("Пиши коротко.", File.ReadAllText(Path.Combine(_folder, "home", ".codex", "AGENTS.md")),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_backup_label_that_is_no_time_and_an_unknown_subscription_are_refused()
    {
        var label = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Toolkit.ApplyAsync("codex", [], ["rules/x"], [], "../../out", CancellationToken.None));
        var unknown = await Assert.ThrowsAsync<BackendException>(() =>
            _remote.Toolkit.ReadAsync("nobody", CancellationToken.None));

        Assert.Equal(BackendErrorCode.InvalidArgument, label.Code);
        Assert.Equal(BackendErrorCode.InvalidArgument, unknown.Code);
    }

    [Fact]
    public async Task The_first_computer_that_claims_the_machine_keeps_it_and_its_toolkit_switch_is_set()
    {
        const string first = "0123456789abcdef0123456789abcdef";
        const string second = "fedcba9876543210fedcba9876543210";

        var claimed = await _remote.Toolkit.ClaimAsync(first, CancellationToken.None);
        var again = await _remote.Toolkit.ClaimAsync(second, CancellationToken.None);
        await _remote.Toolkit.SetEnabledAsync(true, CancellationToken.None);

        Assert.Equal(first, claimed);
        Assert.Equal(first, again);
        Assert.True(_settings.Config.SharedToolkit);
    }

    [Fact]
    public async Task The_owner_is_read_without_a_claim_and_let_go_when_its_toolkit_is_disabled()
    {
        const string first = "0123456789abcdef0123456789abcdef";
        const string second = "fedcba9876543210fedcba9876543210";

        var before = await _remote.Toolkit.OwnerAsync(CancellationToken.None);
        var stillNone = await _remote.Toolkit.OwnerAsync(CancellationToken.None);
        await _remote.Toolkit.ClaimAsync(first, CancellationToken.None);
        var owned = await _remote.Toolkit.OwnerAsync(CancellationToken.None);
        await _remote.Toolkit.SetEnabledAsync(true, CancellationToken.None);
        await _remote.Toolkit.SetEnabledAsync(false, CancellationToken.None);
        var released = await _remote.Toolkit.OwnerAsync(CancellationToken.None);
        var next = await _remote.Toolkit.ClaimAsync(second, CancellationToken.None);

        Assert.Null(before);
        Assert.Null(stillNone);
        Assert.Equal(first, owned);
        Assert.Null(released);
        Assert.False(_settings.Config.SharedToolkit);
        Assert.Equal(second, next);
    }

    private static ToolkitItem Value(PortableItem item)
    {
        return new ToolkitItem(new ToolkitKey(item switch
        {
            PortableRule => ToolkitKind.Rules,
            _ => ToolkitKind.Servers
        }, item.Name), item, ToolkitHashes.Neutral(item));
    }

    private static void Write(string home, string relativePath, string text)
    {
        var file = Path.Combine(home, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
