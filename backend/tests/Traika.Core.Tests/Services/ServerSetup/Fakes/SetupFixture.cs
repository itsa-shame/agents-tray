using Microsoft.Extensions.Logging.Abstractions;
using Traika.Core.Services.Installations.Models;
using Traika.Core.Services.Remote.Models;
using Traika.Core.Services.Remote.Ssh;
using Traika.Core.Services.ServerSetup;
using Traika.Core.Services.ServerSetup.Abstractions;
using Traika.Core.Services.ServerSetup.Archives;
using Traika.Core.Services.ServerSetup.Flows;
using Traika.Core.Services.ServerSetup.Keys;
using Traika.Core.Services.ServerSetup.Records;
using Traika.Core.Services.ServerSetup.Sessions;
using Traika.Core.Services.ServerSetup.Steps;
using Traika.Core.Tests.Services.Remote;
using Traika.Domain.Config.Machines;
using Traika.Domain.Machines;

namespace Traika.Core.Tests.Services.ServerSetup.Fakes;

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
            "traika-fact: os-id=debian", "traika-fact: os-version=12",
            "traika-fact: os-name=Debian GNU/Linux 12 (bookworm)", "traika-fact: machine=x86_64",
            "traika-fact: glibc=2.36", "traika-fact: free-kb=10485760", "traika-fact: systemd=no",
            "traika-fact: sudo=yes", "traika-fact: service-user=no", "traika-fact: missing=tmux,git",
            $"traika-fact: record={record}", .. recordLines.Select(line => "traika-record: " + line)
        ];
    }

    /// <summary>A server on which every step goes well.</summary>
    public SshRun Healthy(FakeCall call)
    {
        if (call.Is(StepScripts.Probe)) return FakeSsh.Ok(Facts());
        if (call.Is(StepScripts.RootCheck)) return FakeSsh.Ok("traika-elevation: sudo-password", "traika-fact: uid=0");
        if (call.Is(StepScripts.Linger)) return FakeSsh.Ok("traika-result: unavailable");
        if (call.Command.Contains("traika-upload", StringComparison.Ordinal))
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
