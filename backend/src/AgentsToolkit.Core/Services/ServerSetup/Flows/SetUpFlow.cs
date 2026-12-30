using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Keys;
using AgentsToolkit.Core.Services.ServerSetup.Sessions;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>
///     A setup (docs/remote-agents/PLAN.md, Setting a machine up, steps 5–7): the root steps as the setup login (record,
///     packages, service user and key, linger, helper), the service user's steps with the chosen key (the archive, the
///     agents), the build recorded by the helper, the check, then the machine stored with its build. Every step is
///     idempotent, so a server set up before (this install's) is repaired or updated in place by the same run.
/// </summary>
public sealed class SetUpFlow(SetupContext context)
{
    /// <summary>What a setup checks before its first step: the request read, the machine it will store.</summary>
    /// <exception cref="ArgumentException">The name or the public key does not read.</exception>
    public SetUpPlan Plan(SetupSession session, SetupRequest request)
    {
        var name = Machine.CheckedName(request.Name) ??
                   throw new ArgumentException($"Not a machine name: {request.Name}", nameof(request));
        var key = PublicKeys.Read(request.PublicKey) ??
                  throw new ArgumentException($"{request.PublicKey} holds no public key.", nameof(request));
        var endpoint = SshEndpoint.Checked(session.Login.Address, session.Login.Port, session.Names.User,
                           key.IdentityFile) ??
                       throw new ArgumentException($"Not a key path ssh can be given: {key.IdentityFile}", nameof(request));
        var servers = context.Store.Servers;
        var id = servers.Items.FirstOrDefault(server => server.Endpoint is { } stored &&
                                                         stored.Address == endpoint.Address &&
                                                         stored.Port == endpoint.Port)?.Id ??
                 MachineIds.For(name, servers.Items.Select(server => server.Id));
        return new SetUpPlan(Machine.Server(id, name, endpoint), PublicKeys.LineOf(request.PublicKey),
            request.Agents.Distinct().ToList(), request.AgentsSudo == true);
    }

    public async Task<MachineRunOutcome> RunAsync(SetupRun run, SetupSession session, SetUpPlan plan)
    {
        if (session.Probe.Failure is { } refused) throw new SetupFailedException(refused);

        var archive = SharedSteps.ArchiveFor(context, session.Probe.Architecture);
        var owner = context.InstallId.Value;
        var setup = SetupTarget.OfSession(context.Remote, session);
        var names = session.Names;
        await RootAsync(run, setup, SetupStep.Prepare,
                names.Script(StepScripts.Step(StepScripts.Prepare, StepParameter.Owner(owner))))
            .ConfigureAwait(false);
        await RootAsync(run, setup, SetupStep.Packages,
            names.Script(StepScripts.Step(StepScripts.Packages, StepParameter.JobToken(SharedSteps.NewToken()))),
            StepLimits.Job)
            .ConfigureAwait(false);
        await RootAsync(run, setup, SetupStep.ServiceUser, names.Script(StepScripts.Step(StepScripts.ServiceUser,
            StepParameter.Owner(owner), StepParameter.Key(plan.KeyLine)))).ConfigureAwait(false);
        await RootAsync(run, setup, SetupStep.Linger,
                names.Script(StepScripts.Step(StepScripts.Linger, StepParameter.Owner(owner))))
            .ConfigureAwait(false);
        await RootAsync(run, setup, SetupStep.Helper,
                names.Script(StepScripts.InstallHelperStep(owner, plan.AgentsSudo)))
            .ConfigureAwait(false);

        var service = SetupTarget.OfServiceUser(context.Remote, plan.Machine.Endpoint!);
        await SharedSteps.UploadAsync(context, run, service, archive, names).ConfigureAwait(false);
        foreach (var agent in plan.Agents) await AgentAsync(run, service, agent, names).ConfigureAwait(false);
        await RootAsync(run, setup, SetupStep.Record,
            names.Script(StepScripts.HelperRun("update", SharedSteps.NewToken())), StepLimits.Job).ConfigureAwait(false);

        string build;
        try
        {
            build = await SharedSteps.VerifyAsync(context, run, plan.Machine).ConfigureAwait(false);
        }
        catch (SetupFailedException)
        {
            // The relay wrote the machine into the tray's SSH configuration before it is stored: take it out again.
            WriteConfigAgain(run);
            throw;
        }

        var stored = plan.Machine with { KnownBuild = build };
        context.Store.Save(stored);
        return new MachineRunOutcome { Machine = stored };
    }

    private void WriteConfigAgain(SetupRun run)
    {
        try
        {
            context.Remote.WriteConfig(context.Store.Servers);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            context.Logger.LogWarning(error, "setup {Run}: could not write the SSH configuration again", run.Id);
        }
    }

    /// <summary>A root step as the setup login; linger's "unavailable" (no systemd) is reported as such.</summary>
    private static async Task RootAsync(SetupRun run, SetupTarget setup, SetupStep step, string script,
        StepLimits? limits = null)
    {
        run.Report(step, StepState.Running);
        var output = await run.ScriptAsync(setup, script, true, step, limits ?? StepLimits.Short).ConfigureAwait(false);
        run.Report(step, output.Has(StepOutput.Result, "unavailable") ? StepState.Unavailable : StepState.Done);
    }

    /// <summary>One agent's CLI by its vendor's installer, as the service user, as a job.</summary>
    private async Task AgentAsync(SetupRun run, SetupTarget service, AgentKind agent, ServerNames names)
    {
        run.Report(SetupStep.Agent, StepState.Running, agent);
        var installer = context.Installers(agent);
        var script = StepScripts.Step(StepScripts.Agent, StepParameter.JobToken(SharedSteps.NewToken()),
            new StepParameter("command", AgentKinds.CommandName(agent)), new StepParameter("url", installer.Shell),
            new StepParameter("runner", installer.Runner));
        await run.ScriptAsync(service, names.Script(script), false, SetupStep.Agent, StepLimits.Job, agent).ConfigureAwait(false);
        run.Report(SetupStep.Agent, StepState.Done, agent);
    }
}
