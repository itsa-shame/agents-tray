using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;

namespace AgentsToolkit.WinUI.Common.Shell.Demo;

/// <summary>
///     The machines' calls answered with made-up values for <c>--screenshots</c>: a host key, two public keys, a probe of
///     an Ubuntu server (or one with an older server part there), and a setup that reports its first steps and then waits
///     (or fails at the packages), so each step of the Add machine window can be captured. Nothing reaches a backend.
/// </summary>
public sealed class DemoMachineActions(string build) : IMachinesActions
{
    /// <summary>The probe finds this tray's server part of an older build (decision 20's choice).</summary>
    public bool OlderThere { get; init; }

    /// <summary>The setup fails at the packages step instead of waiting.</summary>
    public bool FailSetUp { get; init; }

    public string ThisBuild => build;

    public event Action<MachineProgress>? Progress;

    private static readonly string[] AptLines =
    [
        "Reading package lists...", "Building dependency tree...", "The following NEW packages will be installed:",
        "  bubblewrap libevent-core-2.1-7t64 tmux", "Get:1 http://archive.ubuntu.com/ubuntu resolute/main amd64 tmux",
        "Unpacking tmux (3.5a-3) ...", "Setting up tmux (3.5a-3) ..."
    ];

    public Task<HostKeyOffer> HostKeyAsync(string address, int port)
    {
        return Task.FromResult(new HostKeyOffer(address, port, false)
            { KeyType = "ssh-ed25519", Fingerprint = "SHA256:9Q3cT1ZgZbqSyqUGTxQjVHq3XU0aQ7ZlZ0q5cGvYd4E" });
    }

    public Task<HostKeyOffer> TrustHostKeyAsync(string address, int port, string fingerprint)
    {
        return Task.FromResult(new HostKeyOffer(address, port, true) { KeyType = "ssh-ed25519", Fingerprint = fingerprint });
    }

    public Task<IReadOnlyList<PublicKeyFile>> PublicKeysAsync()
    {
        return Task.FromResult<IReadOnlyList<PublicKeyFile>>(
        [
            new PublicKeyFile(@"C:\Users\user\.ssh\id_ed25519.pub", "ssh-ed25519",
                "SHA256:Qb2xk1yO3nH0b3uY7k1uWq8fJ0xQm2p4rT6vS8wX9yA") { IdentityFile = @"C:\Users\user\.ssh\id_ed25519" },
            new PublicKeyFile(@"C:\Users\user\.ssh\id_rsa.pub", "ssh-rsa",
                "SHA256:3mF8pZ1cV7bN5kL0qW2eR4tY6uI8oP9aS1dF3gH5jK7") { IdentityFile = @"C:\Users\user\.ssh\id_rsa" }
        ]);
    }

    public Task<PublicKeyFile> CreateKeyAsync()
    {
        return Task.FromResult(new PublicKeyFile(@"C:\Users\user\.ssh\id_ed25519_agents_toolkit.pub", "ssh-ed25519",
            "SHA256:Lk2Jh4Gf6Ds8Aq0Wz1Xc3Vb5Nm7Mq9Rt2Ey4Ui6Op8") { IdentityFile = @"C:\Users\user\.ssh\id_ed25519_agents_toolkit" });
    }

    public Task<MachineProbe> ProbeAsync(SetupLogin login)
    {
        return Task.FromResult(new MachineProbe
        {
            Session = "0123456789abcdef0123456789abcdef", OsId = "ubuntu", OsVersion = "26.04",
            OsName = "Ubuntu 26.04 LTS", Cpu = "x86_64", Architecture = ServerArchitecture.X64,
            RootAccess = RootAccess.SudoPassword, FreeMegabytes = 48_000, Glibc = "2.43", Systemd = true,
            MissingPackages = OlderThere ? [] : ["tmux", "bubblewrap"],
            Existing = OlderThere
                ? new ExistingInstall(ExistingInstallKind.Older) { Build = "0.9.0+0123456", UserCreated = true }
                : null
        });
    }

    public async Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request)
    {
        Progress?.Invoke(new MachineProgress(run, SetupStep.Prepare, StepState.Running));
        Progress?.Invoke(new MachineProgress(run, SetupStep.Prepare, StepState.Done));
        Progress?.Invoke(new MachineProgress(run, SetupStep.Packages, StepState.Running));
        foreach (var line in AptLines) Progress?.Invoke(new MachineProgress(run, SetupStep.Packages, StepState.Running) { Output = line });

        if (FailSetUp)
        {
            var failure = new SetupFailure(SetupFailureReason.StepFailed,
                "E: Failed to fetch http://archive.ubuntu.com/ubuntu/pool/main/t/tmux/tmux_3.5a-3_amd64.deb  Hash Sum mismatch")
            {
                Step = SetupStep.Packages
            };
            Progress?.Invoke(new MachineProgress(run, SetupStep.Packages, StepState.Failed) { Failure = failure });
            return MachineRunOutcome.Failed(failure);
        }

        // The screenshot shows the run under way: the call never answers.
        await new TaskCompletionSource().Task;
        return new MachineRunOutcome();
    }

    public Task<MachineRunOutcome> UpdateAsync(string run, string machineId)
    {
        return Task.FromResult(new MachineRunOutcome());
    }

    public Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data)
    {
        Progress?.Invoke(new MachineProgress(run, SetupStep.Clean, StepState.Done));
        Progress?.Invoke(new MachineProgress(run, SetupStep.Confirm, StepState.Done));
        return Task.FromResult(new MachineRunOutcome { KeptPackages = ["git"] });
    }

    public Task<bool> CancelAsync(string run)
    {
        return Task.FromResult(false);
    }

    public void EndSession(string session)
    {
    }

    public Task<string?> RenameAsync(string machineId, string name)
    {
        return Task.FromResult<string?>(null);
    }

    public Task RemoveAsync(Machine machine)
    {
        return Task.CompletedTask;
    }

    public Task<string?> PickKeyFileAsync()
    {
        return Task.FromResult<string?>(null);
    }

    public void OpenAddMachine()
    {
    }

    public void OpenClean(Machine machine)
    {
    }
}
