using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Probe;
using AgentsToolkit.Core.Services.ServerSetup.Sessions;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>
///     A clean (docs/remote-agents/PLAN.md, decision 21) by the root helper: through the service user's sudoers rule
///     with the key (a stored server), or the helper's text through a setup login's wrapper (an install of another tray,
///     a broken one, or one whose rule is gone). Then the confirmation that it is gone (with every kind of data, the
///     account too), and the machine forgotten here. Packages something else came to need are kept and named.
/// </summary>
public sealed class CleanFlow(SetupContext context)
{
    /// <summary>How long a full clean through the service user may take to remove the account after its session ended.</summary>
    private static readonly TimeSpan AccountGoneWithin = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(3);

    public async Task<MachineRunOutcome> ThroughHelperAsync(SetupRun run, Machine server, CleanData data)
    {
        var service = SetupTarget.OfMachine(context.Remote, server);
        var helper = ServerNames.Of(server.Endpoint?.User).HelperPath;
        run.Report(SetupStep.Clean, StepState.Running);
        var output = await run.CommandAsync(service,
            RemoteCommand.Reporting(["sudo", "-n", helper, .. Words(data)]), SetupStep.Clean,
            StepLimits.Job, true).ConfigureAwait(false);
        run.Report(SetupStep.Clean, StepState.Done);

        run.Report(SetupStep.Confirm, StepState.Running);
        if (data.IsEverything) await AccountGoneAsync(run, service).ConfigureAwait(false);
        else
            await run.CommandAsync(service, RemoteCommand.Reporting("test", "!", "-e", helper),
                SetupStep.Confirm, StepLimits.Probe, false).ConfigureAwait(false);
        run.Report(SetupStep.Confirm, StepState.Done);

        context.Store.Remove(server.Id);
        return new MachineRunOutcome { KeptPackages = Kept(output) };
    }

    public async Task<MachineRunOutcome> ThroughSessionAsync(SetupRun run, SetupSession session, CleanData data,
        string? machineId)
    {
        var setup = SetupTarget.OfSession(context.Remote, session);
        run.Report(SetupStep.Clean, StepState.Running);
        var output = await run.ScriptAsync(setup, session.Names.Script(StepScripts.HelperRun(Words(data))), true, SetupStep.Clean,
            StepLimits.Job).ConfigureAwait(false);
        run.Report(SetupStep.Clean, StepState.Done);

        run.Report(SetupStep.Confirm, StepState.Running);
        var look = await run.ScriptAsync(setup, session.Names.Script(StepScripts.Step(StepScripts.Probe)), false, SetupStep.Confirm,
            StepLimits.Probe).ConfigureAwait(false);
        if (!IsCleaned(look, data, session.Probe.Existing))
            throw SetupFailedException.Of(SetupFailureReason.StepFailed, SetupStep.Confirm,
                string.Join("\n", look.All(StepOutput.Fact).Concat(look.All(StepOutput.Record))));
        run.Report(SetupStep.Confirm, StepState.Done);

        // The setup goes on through this session (decision 20's Clean first): it reads the server as the clean left it,
        // not as the probe found it before (another install's part there would still refuse it).
        context.Sessions.Update(session.Id, opened => opened with
        {
            Probe = ProbeAfter(opened.Probe, look, context.InstallId.Value, context.Build),
            // Nothing left of an older install: a setup that follows makes one of today's names.
            Names = look.Facts().GetValueOrDefault("record") == ProbeFacts.NoRecord && !ProbeFacts.HasServiceUser(look)
                ? ServerNames.Current
                : opened.Names
        });
        ForgetMachines(session, machineId);
        return new MachineRunOutcome { KeptPackages = Kept(output) };
    }

    /// <summary>
    ///     A session's probe after a clean through it: the facts of the clean's own look (the install record, the account,
    ///     what is missing), the way to root as the probe found it, and the refusal they call for now (none, once the part
    ///     that refused the setup is gone).
    /// </summary>
    public static MachineProbe ProbeAfter(MachineProbe before, StepOutput look, string owner, string build)
    {
        var probe = ProbeFacts.Read(look, owner, build) with { RootAccess = before.RootAccess, Session = before.Session };
        var taken = ProbeFacts.HasServiceUser(look) && probe.Existing is null;
        return probe with { Failure = ServerSupport.Refusal(probe, taken) };
    }

    /// <summary>
    ///     What a look after a clean must show: with every kind, no record and (when the install made it) no account;
    ///     else no server part, the record left only as <c>cleaned</c> (the account kept is this install's).
    /// </summary>
    public static bool IsCleaned(StepOutput look, CleanData data, ExistingInstall? before)
    {
        var record = look.Facts().GetValueOrDefault("record");
        if (data.IsEverything)
            return record == ProbeFacts.NoRecord &&
                   (before is not { UserCreated: true } || !ProbeFacts.HasServiceUser(look));

        return record == ProbeFacts.NoRecord ||
               (record == ProbeFacts.RecordThere &&
                look.All(StepOutput.Record).Any(line => line.Contains("\"state\": \"cleaned\"", StringComparison.Ordinal)));
    }

    /// <summary>The helper's words: <c>clean &lt;token&gt;</c> and the data kinds ticked.</summary>
    private static string[] Words(CleanData data)
    {
        var words = new List<string> { "clean", SharedSteps.NewToken() };
        if (data.SignIns) words.Add("sign-ins");
        if (data.Transcripts) words.Add("transcripts");
        if (data.Projects) words.Add("projects");
        return [.. words];
    }

    /// <summary>
    ///     A full clean asked by the service user's own session removes the account once that session has ended: the key
    ///     login is refused from then on.
    /// </summary>
    private static async Task AccountGoneAsync(SetupRun run, SetupTarget service)
    {
        var deadline = DateTime.UtcNow + AccountGoneWithin;
        while (true)
        {
            try
            {
                await run.SshAsync(service, RemoteCommand.Reporting("true"), null, SetupStep.Confirm, StepLimits.Probe)
                    .ConfigureAwait(false);
            }
            catch (SetupFailedException refused) when (refused.Failure.Reason == SetupFailureReason.AuthenticationFailed)
            {
                return;
            }
            catch (SetupFailedException lost) when (!StepFailures.IsFinal(lost.Failure) &&
                                                     lost.Failure.Reason != SetupFailureReason.Cancelled)
            {
                // A login that met the removal half way (its processes stopped, the account expired): not gone yet.
            }

            if (DateTime.UtcNow > deadline)
                throw SetupFailedException.Of(SetupFailureReason.StepFailed, SetupStep.Confirm,
                    "the service user still logs in");
            await Task.Delay(PollEvery, run.Cancel).ConfigureAwait(false);
        }
    }

    private void ForgetMachines(SetupSession session, string? machineId)
    {
        if (machineId is not null) context.Store.Remove(machineId);
        foreach (var server in context.Store.Servers.Items.Where(server =>
                     server.Endpoint is { } endpoint && endpoint.Address == session.Login.Address &&
                     endpoint.Port == session.Login.Port))
            context.Store.Remove(server.Id);
    }

    private static IReadOnlyList<string> Kept(StepOutput output)
    {
        return output.All(StepOutput.Kept)
            .SelectMany(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}
