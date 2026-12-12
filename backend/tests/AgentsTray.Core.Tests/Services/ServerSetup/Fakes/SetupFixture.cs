using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;
using AgentsTray.Core.Services.ServerSetup;
using AgentsTray.Core.Services.ServerSetup.Abstractions;
using AgentsTray.Core.Services.ServerSetup.Archives;
using AgentsTray.Core.Services.ServerSetup.Flows;
using AgentsTray.Core.Services.ServerSetup.Keys;
using AgentsTray.Core.Services.ServerSetup.Records;
using AgentsTray.Core.Services.ServerSetup.Sessions;
using AgentsTray.Core.Services.ServerSetup.Steps;
using AgentsTray.Core.Tests.Services.Remote;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Machines;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.ServerSetup.Fakes;

/// <summary>
///     The setup service over fakes: a server that answers every step well unless a test says otherwise
///     (<see cref="FakeSsh.Answer" />), a scratch folder with this tray's archive, the user's key pair and the install id.
/// </summary>
internal sealed class SetupFixture : IDisposable
{
    public const string Build = "0.10.0+1111111";

    public const string Version = "0.10.0";

    public const string Password = "s3cret pass'word";

    public const string Address = "203.0.113.10";

    public FakeSsh Ssh { get; } = new();

    public FakeRemote Remote { get; } = new();

    public FakeStore Store { get; } = new();

    public List<Machine> Verified { get; } = [];

    public ServerSetupService Service { get; }

    public List<MachineProgress> Progress { get; } = [];

    public string KeyFile => Path.Combine(_dir.Path, "keys", "id_ed25519.pub");

    public string Owner { get; }

    /// <summary>Why verify fails; null: it answers with <see cref="Build" />.</summary>
    public Exception? VerifyFailure { get; set; }

    private readonly TempDir _dir = new();

    public SetupFixture()
    {
        Directory.CreateDirectory(_dir.Combine("server"));
        File.WriteAllBytes(_dir.Combine("server", ServerArchives.NameOf(Version, ServerArchitecture.X64) + ".tar.gz"),
            [1, 2, 3, 4]);
        Directory.CreateDirectory(_dir.Combine("keys"));
        File.WriteAllText(_dir.Combine("keys", "id_ed25519"), "private");
        File.WriteAllText(KeyFile, $"ssh-ed25519 {HostKeyLinesTests.Ed25519} user@workstation\n");
        var installId = new InstallId(_dir.Combine("data", "install-id"), NullLogger.Instance);
        Owner = installId.Value;
        var context = new SetupContext(Remote, Ssh, Store, new Verifier(this),
            new ServerArchives(_dir.Combine("server"), Version), installId, Build,
            _ => new InstallerScripts("https://example.invalid/install.ps1", "https://example.invalid/install.sh", "bash"),
            new SetupSessions(TimeProvider.System), NullLogger.Instance);
        var keys = new PublicKeys(_dir.Combine("keys"));
        Service = new ServerSetupService(context, keys, new KeyMaker(keys, new FakeRunner((_, _) => FakeRunner.Ok()), () => null),
            TimeSpan.Zero);
        Service.Progress += (_, progress) =>
        {
            lock (Progress) Progress.Add(progress);
        };
        Ssh.Answer = Healthy;
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    public static SetupLogin Login(string? password = Password)
    {
        return new SetupLogin(Address, 22, "admin", SetupAuth.Password) { Password = password };
    }

    /// <summary>A probe that opens a session; its id.</summary>
    public async Task<string> OpenSessionAsync()
    {
        var probe = await Service.ProbeAsync(Login());
        return probe.Session ?? throw new InvalidOperationException($"no session: {probe.Failure}");
    }

    public SetupRequest Request(params Domain.Agents.AgentKind[] agents)
    {
        return new SetupRequest("Build server", KeyFile, agents);
    }

    /// <summary>The facts probe.sh prints on a fresh Debian 12.</summary>
    public static string[] Facts(string record = "no", params string[] recordLines)
    {
        return
        [
            "agents-tray-fact: os-id=debian", "agents-tray-fact: os-version=12",
            "agents-tray-fact: os-name=Debian GNU/Linux 12 (bookworm)", "agents-tray-fact: machine=x86_64",
            "agents-tray-fact: glibc=2.36", "agents-tray-fact: free-kb=10485760", "agents-tray-fact: systemd=no",
            "agents-tray-fact: sudo=yes", "agents-tray-fact: service-user=no", "agents-tray-fact: missing=tmux,git",
            $"agents-tray-fact: record={record}", .. recordLines.Select(line => "agents-tray-record: " + line)
        ];
    }

    /// <summary>A server on which every step goes well.</summary>
    public SshRun Healthy(FakeCall call)
    {
        if (call.Is(StepScripts.Probe)) return FakeSsh.Ok(Facts());
        if (call.Is(StepScripts.RootCheck)) return FakeSsh.Ok("agents-tray-elevation: sudo-password", "agents-tray-fact: uid=0");
        if (call.Is(StepScripts.Linger)) return FakeSsh.Ok("agents-tray-result: unavailable");
        if (call.Command.Contains("agents-tray-upload", StringComparison.Ordinal))
            return FakeSsh.Ok($"build {Build} is current");
        return FakeSsh.Ok("did it");
    }

    private sealed class Verifier(SetupFixture fixture) : IServerVerifier
    {
        public Task<string> VerifyAsync(Machine server, CancellationToken cancel)
        {
            fixture.Verified.Add(server);
            return fixture.VerifyFailure is { } failure ? Task.FromException<string>(failure) : Task.FromResult(Build);
        }
    }
}
