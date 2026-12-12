using System.Security.Cryptography;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.ServerSetup.Archives;
using AgentsTray.Core.Services.ServerSetup.Failures;
using AgentsTray.Core.Services.ServerSetup.Probe;
using AgentsTray.Core.Services.ServerSetup.Steps;
using AgentsTray.Domain.Machines;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Core.Services.ServerSetup.Flows;

/// <summary>The steps a setup and an update share: the archive found and sent, the helper's update, the check.</summary>
public static class SharedSteps
{
    /// <summary>The root helper by its fixed path, which the service user's one sudoers rule allows.</summary>
    public const string HelperPath = "/usr/local/lib/agents-tray-remote/agents-tray-remote";

    /// <summary>A job's token: new for each run of a step (the same step tried again keeps it and follows the job).</summary>
    public static string NewToken()
    {
        return Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
    }

    /// <summary>This tray's archive for the architecture.</summary>
    /// <exception cref="SetupFailedException">It carries none.</exception>
    public static ServerArchive ArchiveFor(SetupContext context, ServerArchitecture? architecture)
    {
        if (architecture is not { } known)
            throw SetupFailedException.Of(SetupFailureReason.UnsupportedArchitecture, SetupStep.Upload, "");

        return context.Archives.Find(known) ?? throw SetupFailedException.Of(SetupFailureReason.ArchiveMissing,
            SetupStep.Upload, Path.Combine(context.Archives.Folder, ServerArchives.NameOf("*", known) + ".tar.gz"));
    }

    /// <summary>The archive sent as the service user, unpacked into its build's folder and made current.</summary>
    public static async Task UploadAsync(SetupContext context, SetupRun run, SetupTarget service, ServerArchive archive)
    {
        run.Report(SetupStep.Upload, StepState.Running);
        var hash = await Task.Run(() => ServerArchives.Sha256Of(archive.File), run.Cancel).ConfigureAwait(false);
        var command = UploadCommand.For(archive.Size, hash, context.Build, archive.Folder);
        var sent = await run.SshAsync(service, command, async (stdin, cancel) =>
        {
            await using var file = File.OpenRead(archive.File);
            await file.CopyToAsync(stdin, cancel).ConfigureAwait(false);
        }, SetupStep.Upload, StepLimits.Upload).ConfigureAwait(false);
        // The upload's own refusal (a damaged archive) or the script's failure.
        if (sent.ExitCode != 0) throw run.Failed(StepFailures.Script(sent, StepOutput.Of(sent.Lines), SetupStep.Upload));

        run.Report(SetupStep.Upload, StepState.Done);
    }

    /// <summary>The root helper's update through the service user's sudoers rule: packages ensured, the build recorded.</summary>
    public static async Task HelperUpdateAsync(SetupRun run, SetupTarget service)
    {
        run.Report(SetupStep.Record, StepState.Running);
        await run.CommandAsync(service, RemoteCommand.Reporting("sudo", "-n", HelperPath, "update", NewToken()),
            SetupStep.Record, StepLimits.Job, true).ConfigureAwait(false);
        run.Report(SetupStep.Record, StepState.Done);
    }

    /// <summary>The service user's key login, relay and hello with the build check; the build it answered with.</summary>
    public static async Task<string> VerifyAsync(SetupContext context, SetupRun run, ServerMachine pending)
    {
        run.Report(SetupStep.Verify, StepState.Running);
        try
        {
            var build = await context.Verifier.VerifyAsync(pending, run.Cancel).ConfigureAwait(false);
            run.Report(SetupStep.Verify, StepState.Done);
            return build;
        }
        catch (OperationCanceledException) when (run.Cancel.IsCancellationRequested)
        {
            throw SetupFailedException.Of(SetupFailureReason.Cancelled, SetupStep.Verify, "");
        }
    }

    /// <summary>The service user's own look at the server part: the probe's facts without elevation.</summary>
    public static async Task<MachineProbeFacts> LookAsync(SetupContext context, SetupRun run, SetupTarget service)
    {
        var output = await run.ScriptAsync(service, StepScripts.Step(StepScripts.Probe), false, SetupStep.Probe,
            StepLimits.Probe).ConfigureAwait(false);
        return new MachineProbeFacts(ProbeFacts.Read(output, context.InstallId.Value, context.Build), output);
    }
}
