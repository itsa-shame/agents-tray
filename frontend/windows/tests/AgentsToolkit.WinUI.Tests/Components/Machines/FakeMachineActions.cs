using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

/// <summary>The machines' calls recorded and answered from what a test sets; runs answer when the test lets them.</summary>
internal sealed class FakeMachineActions : IMachinesActions
{
    public HostKeyOffer Offer { get; set; } = new("203.0.113.10", 22, false)
        { KeyType = "ssh-ed25519", Fingerprint = "SHA256:abc" };

    public bool TrustAnswers { get; set; } = true;

    public IReadOnlyList<PublicKeyFile> Keys { get; set; } =
    [
        new("/home/user/.ssh/id_rsa.pub", "ssh-rsa", "SHA256:rsa") { IdentityFile = "/home/user/.ssh/id_rsa" },
        new("/home/user/.ssh/id_ed25519.pub", "ssh-ed25519", "SHA256:ed") { IdentityFile = "/home/user/.ssh/id_ed25519" }
    ];

    public MachineProbe Probe { get; set; } = new()
    {
        Session = "session-1", OsName = "Ubuntu 26.04 LTS", Cpu = "x86_64", RootAccess = RootAccess.SudoPassword,
        FreeMegabytes = 2048, MissingPackages = ["tmux"]
    };

    /// <summary>What setUp, update and clean answer; a test completes it (null: they answer at once, well).</summary>
    public TaskCompletionSource<MachineRunOutcome>? Run { get; set; }

    public List<SetupLogin> Logins { get; } = [];

    public List<(string Run, string Session, SetupRequest Request)> SetUps { get; } = [];

    public List<(string? Machine, string? Session, CleanData Data)> Cleans { get; } = [];

    public List<string> Ended { get; } = [];

    public List<string> Cancelled { get; } = [];

    public string? RenameError { get; set; }

    public string ThisBuild => "0.10.0+abc1234";

    public event Action<MachineProgress>? Progress;

    /// <summary>A trust call was made.</summary>
    public event Action? Trusted;

    public void Report(MachineProgress progress)
    {
        Progress?.Invoke(progress);
    }

    public Task<HostKeyOffer> HostKeyAsync(string address, int port)
    {
        return Task.FromResult(Offer with { Address = address, Port = port });
    }

    public Task<HostKeyOffer> TrustHostKeyAsync(string address, int port, string fingerprint)
    {
        Trusted?.Invoke();
        return Task.FromResult(Offer with { Trusted = TrustAnswers });
    }

    public Task<IReadOnlyList<PublicKeyFile>> PublicKeysAsync()
    {
        return Task.FromResult(Keys);
    }

    public Task<PublicKeyFile> CreateKeyAsync()
    {
        return Task.FromResult(new PublicKeyFile("/home/user/.ssh/id_ed25519_agents_toolkit.pub", "ssh-ed25519", "SHA256:new"));
    }

    public Task<MachineProbe> ProbeAsync(SetupLogin login)
    {
        Logins.Add(login);
        return Task.FromResult(Probe);
    }

    public Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request)
    {
        SetUps.Add((run, session, request));
        return RunAnswer();
    }

    public Task<MachineRunOutcome> UpdateAsync(string run, string machineId)
    {
        return RunAnswer();
    }

    public Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data)
    {
        Cleans.Add((machineId, session, data));
        return RunAnswer();
    }

    public Task<bool> CancelAsync(string run)
    {
        Cancelled.Add(run);
        return Task.FromResult(true);
    }

    public void EndSession(string session)
    {
        Ended.Add(session);
    }

    public Task<string?> RenameAsync(string machineId, string name)
    {
        return Task.FromResult(RenameError);
    }

    public Task RemoveAsync(Machine machine)
    {
        return Task.CompletedTask;
    }

    public Task<string?> PickKeyFileAsync()
    {
        return Task.FromResult<string?>("/home/user/.ssh/admin_key");
    }

    public void OpenAddMachine()
    {
    }

    public void OpenClean(Machine machine)
    {
    }

    private Task<MachineRunOutcome> RunAnswer()
    {
        return Run?.Task ?? Task.FromResult(new MachineRunOutcome());
    }
}
