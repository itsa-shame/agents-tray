using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>
///     An update of a stored server (docs/remote-agents/PLAN.md, decision 12), with the key alone: the service user
///     looks at the server part (it must be this install's), sends this tray's archive, the root helper ensures the
///     packages and records the build through the one sudoers rule, then the check, and the machine is stored with the
///     build it answered with. The helper itself is replaced only by a setup with a setup login (an update in place).
/// </summary>
public sealed class UpdateFlow(SetupContext context)
{
    public async Task<MachineRunOutcome> RunAsync(SetupRun run, Machine server)
    {
        var service = SetupTarget.OfMachine(context.Remote, server);
        var names = ServerNames.Of(server.Endpoint?.User);
        run.Report(SetupStep.Probe, StepState.Running);
        var look = await SharedSteps.LookAsync(context, run, service, names).ConfigureAwait(false);
        var refusal = look.Probe.Existing?.Kind switch
        {
            null => SetupFailureReason.NotInstalled,
            ExistingInstallKind.Foreign => SetupFailureReason.ForeignInstall,
            ExistingInstallKind.Broken => SetupFailureReason.BrokenInstall,
            ExistingInstallKind.Newer => SetupFailureReason.NewerInstall,
            _ => (SetupFailureReason?)null
        };
        if (refusal is { } reason)
            throw SetupFailedException.Of(reason, SetupStep.Probe, look.Probe.Existing?.Build ?? "");
        run.Report(SetupStep.Probe, StepState.Done);

        var archive = SharedSteps.ArchiveFor(context, look.Probe.Architecture);
        await SharedSteps.UploadAsync(context, run, service, archive, names).ConfigureAwait(false);
        await SharedSteps.HelperUpdateAsync(run, service, names).ConfigureAwait(false);
        var build = await SharedSteps.VerifyAsync(context, run, server).ConfigureAwait(false);
        var stored = server with { KnownBuild = build };
        context.Store.Save(stored);
        return new MachineRunOutcome { Machine = stored };
    }
}
