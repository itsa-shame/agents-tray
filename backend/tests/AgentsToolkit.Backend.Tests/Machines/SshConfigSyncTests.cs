using System.Collections.Concurrent;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Askpass;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Backend.Tests.Machines;

public sealed class SshConfigSyncTests
{
    private static readonly ServerMachine Build = ServerMachine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null));

    private readonly AppState _state = new(new AppPaths("/home/user/.local/share/AgentsToolkit"),
        AppConfig.Defaults("/home/user"), AccountsState.Initial(DateTimeOffset.UnixEpoch), new UnsavedSettingsStore());

    private readonly RecordingRemote _remote = new("/home/user/.local/share/AgentsToolkit/ssh/config");

    [Fact]
    public void A_tray_without_servers_writes_nothing_until_one_is_added_and_other_changes_write_nothing()
    {
        new SshConfigSync(_state, _remote, NullLogger<SshConfigSync>.Instance).Start();

        _state.UpdateConfig(_state.Config with { Language = Language.Ru });
        _state.UpdateConfig(_state.Config with { Machines = new StoredMachines([Build]) });
        _state.UpdateConfig(_state.Config with { Language = Language.En });

        Assert.Equal([new StoredMachines([Build])], _remote.Written);
    }

    [Fact]
    public async Task A_file_left_from_removed_servers_is_written_again_at_the_start()
    {
        var file = Path.Combine(Path.GetTempPath(), "att-sshcfg-" + Guid.NewGuid().ToString("N")[..8]);
        await File.WriteAllTextAsync(file, "Host agents-toolkit-old\n");
        try
        {
            var remote = new RecordingRemote(file);
            new SshConfigSync(_state, remote, NullLogger<SshConfigSync>.Instance).Start();

            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (remote.Written.Count == 0 && DateTime.UtcNow < deadline) await Task.Delay(10);

            Assert.Equal([StoredMachines.None], remote.Written);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void A_failed_write_is_logged_and_tried_again_on_the_next_change()
    {
        _remote.Fail = true;
        new SshConfigSync(_state, _remote, NullLogger<SshConfigSync>.Instance);

        _state.UpdateConfig(_state.Config with { Machines = new StoredMachines([Build]) });
        _remote.Fail = false;
        _state.UpdateConfig(_state.Config with { Language = Language.Ru });

        Assert.Equal([new StoredMachines([Build])], _remote.Written);
    }

    /// <summary>The SSH layer as far as the sync uses it: the configurations it was asked to write.</summary>
    private sealed class RecordingRemote(string configFile) : IRemoteService
    {
        public string ConfigFile => configFile;

        public AskpassVault Askpass { get; } = new();

        public bool Fail { get; set; }

        public IReadOnlyList<StoredMachines> Written => [.. _written];

        private readonly ConcurrentQueue<StoredMachines> _written = new();

        public bool WriteConfig(StoredMachines machines)
        {
            if (Fail) throw new IOException("disk full");

            _written.Enqueue(machines);
            return true;
        }

        public SshTarget TargetOf(ServerMachine server)
        {
            throw new NotSupportedException();
        }

        public SshProcess StartRelay(ServerMachine server, RelayForward? forward = null)
        {
            throw new NotSupportedException();
        }

        public HostKeyScan ScanHostKeys(string address, int port)
        {
            throw new NotSupportedException();
        }

        public void TrustHostKey(string address, int port, HostKey key)
        {
            throw new NotSupportedException();
        }

        public ProcessStartSpec PasswordCommand(SshLogin login, RemoteCommand command, AskpassTicket ticket)
        {
            throw new NotSupportedException();
        }

        public ProcessStartSpec KeyCommand(SshLogin login, string? identityFile, RemoteCommand command)
        {
            throw new NotSupportedException();
        }

        public ProcessStartSpec ServerCommand(ServerMachine server, RemoteCommand command)
        {
            throw new NotSupportedException();
        }

        public ProcessStartSpec TerminalCommand(ServerMachine server, RemoteCommand command)
        {
            throw new NotSupportedException();
        }

        public bool IsTrusted(string address, int port, HostKey key)
        {
            throw new NotSupportedException();
        }

        public bool ForgetHostKey(string address, int port)
        {
            throw new NotSupportedException();
        }
    }
}
