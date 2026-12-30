using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>What the Add machine form and the clean dialog would ask of the backend, step by step, for the tests.</summary>
internal sealed class SetupDriver(TestBackend backend, ITestServer server, string password, ITestOutputHelper output)
{
    /// <summary>The id the last run got (the tests follow its progress by it).</summary>
    public string LastRun => $"run-{_runs}";

    private int _runs;

    /// <summary>The host key read and confirmed, as the form does before the first login.</summary>
    public async Task TrustHostKeyAsync()
    {
        var offer = await backend.Client.Machines.HostKeyAsync(server.Address, server.Port);
        Assert.Null(offer.Failure);
        Assert.False(offer.Trusted);
        var trusted = await backend.Client.Machines.TrustHostKeyAsync(server.Address, server.Port, offer.Fingerprint!);
        Assert.True(trusted.Trusted);
    }

    public Task<MachineProbe> ProbeAsync(string user, SetupAuth auth = SetupAuth.Password, string? identityFile = null,
        string? passwordOverride = null, bool withPassword = true)
    {
        return backend.Client.Machines.ProbeAsync(new SetupLogin(server.Address, server.Port, user, auth)
        {
            IdentityFile = identityFile,
            Password = withPassword ? passwordOverride ?? password : null
        });
    }

    /// <summary>A probe that must open a session for a server that can be set up.</summary>
    public async Task<MachineProbe> ProbeOkAsync(string user)
    {
        var probe = await ProbeAsync(user);
        output.WriteLine($"probe: {probe}");
        Assert.True(probe.Failure is null, $"the probe failed: {probe.Failure}");
        Assert.NotNull(probe.Session);
        return probe;
    }

    public async Task<MachineRunOutcome> SetUpAsync(string session, string name, params AgentKind[] agents)
    {
        return await SetUpAsync(session, name, null, agents);
    }

    /// <param name="agentsSudo">Add machine's "Agents may use sudo without a password".</param>
    public async Task<MachineRunOutcome> SetUpAsync(string session, string name, bool? agentsSudo,
        params AgentKind[] agents)
    {
        var keys = await backend.Client.Machines.PublicKeysAsync();
        var key = Assert.Single(keys, item => item.IdentityFile is not null && Path.GetFileName(item.Path) == "id_ed25519.pub");
        return Logged(await backend.Client.Machines.SetUpAsync(NextRun(), session,
            new SetupRequest(name, key.Path, agents, agentsSudo)));
    }

    /// <param name="publicKey">The <c>.pub</c> file to authorize for the service user.</param>
    public async Task<MachineRunOutcome> SetUpWithKeyAsync(string session, string name, string publicKey,
        params AgentKind[] agents)
    {
        return Logged(await backend.Client.Machines.SetUpAsync(NextRun(), session, new SetupRequest(name, publicKey, agents)));
    }

    public async Task<MachineRunOutcome> UpdateAsync(string machineId)
    {
        return Logged(await backend.Client.Machines.UpdateAsync(NextRun(), machineId));
    }

    public async Task<MachineRunOutcome> CleanAsync(string? machineId, string? session, CleanData data)
    {
        return Logged(await backend.Client.Machines.CleanAsync(NextRun(), machineId, session, data));
    }

    private string NextRun()
    {
        return $"run-{++_runs}";
    }

    private MachineRunOutcome Logged(MachineRunOutcome outcome)
    {
        output.WriteLine($"{LastRun}: {(outcome.Failure is { } failure ? $"failed: {failure}" : "done")}");
        foreach (var progress in backend.Progress.Where(item => item.Run == LastRun && item.Output is null))
            output.WriteLine($"  {progress.Step}{(progress.Agent is { } agent ? $" {agent}" : "")}: {progress.State}");
        if (outcome.Failure is not null)
            foreach (var progress in backend.Progress.Where(item => item.Run == LastRun && item.Output is not null).TakeLast(40))
                output.WriteLine($"    | {progress.Output}");
        return outcome;
    }
}
