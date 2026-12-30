using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Probe;
using AgentsToolkit.Core.Services.ServerSetup.Sessions;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>
///     The probe (docs/remote-agents/PLAN.md, Setting a machine up, step 3): two ssh calls as the setup login, the facts
///     without elevation, then a root step that proves the rights (classic sudo cannot tell "not in sudoers" from "needs a
///     password" otherwise). A login that gets root opens a session holding its password for the setUp or clean that
///     follows; one that does not leaves nothing behind.
/// </summary>
public sealed class ProbeFlow(SetupContext context)
{
    public async Task<MachineProbe> ProbeAsync(SetupLogin login, CancellationToken cancel)
    {
        var checkedLogin = Check(login);
        var owner = context.InstallId.Value;
        var ticket = login.Password is { Length: > 0 } password
            ? context.Remote.Askpass.Issue(password, SetupSessions.Lifetime)
            : null;
        var session = new SetupSession(SetupSessions.NewId(), checkedLogin, login.Auth,
            login.Auth == SetupAuth.KeyFile ? login.IdentityFile : null, ticket, new MachineProbe(),
            context.Sessions.Deadline());
        var opened = false;
        try
        {
            var (probe, names) = await RunAsync(session, login.Password, owner, cancel).ConfigureAwait(false);
            if (probe.Session is null) return probe;

            context.Sessions.Open(session with { Probe = probe with { Session = null }, Names = names });
            opened = true;
            return probe;
        }
        finally
        {
            if (!opened) ticket?.Dispose();
        }
    }

    /// <summary>The login's values checked as ssh will read them, and what its kind needs.</summary>
    /// <exception cref="ArgumentException">A value ssh would not read, or what the kind needs is missing.</exception>
    public static SshLogin Check(SetupLogin login)
    {
        var checkedLogin = new SshLogin(login.Address, login.Port, login.User);
        if (login.Password is { } password && (password.Length == 0 || password.AsSpan().IndexOfAny('\n', '\r') >= 0))
            throw new ArgumentException("A password is one line, not empty.", nameof(login));

        switch (login.Auth)
        {
            case SetupAuth.Password when login.Password is null:
                throw new ArgumentException("A password login needs its password.", nameof(login));
            case SetupAuth.KeyFile when login.IdentityFile is null || ValueChecks.FullPath(login.IdentityFile) is null ||
                                        !File.Exists(login.IdentityFile):
                throw new ArgumentException($"Not a key file: {login.IdentityFile}", nameof(login));
            default:
                return checkedLogin;
        }
    }

    /// <summary>What the server is, and the names of the install there (a server an older version set up has its own).</summary>
    private async Task<(MachineProbe Probe, ServerNames Names)> RunAsync(SetupSession session, string? password, string owner,
        CancellationToken cancel)
    {
        using var run = new SetupRun("probe", SecretScrubber.For(password), context.Ssh, _ => { }, context.Logger);
        await using var link = cancel.Register(run.CancelRun).ConfigureAwait(false);
        var target = SetupTarget.OfSession(context.Remote, session);
        var probe = new MachineProbe();
        var names = ServerNames.Current;
        try
        {
            var facts = await run.ScriptAsync(target, StepScripts.Step(StepScripts.Probe), false, SetupStep.Probe,
                StepLimits.Probe).ConfigureAwait(false);
            if (facts.Facts().GetValueOrDefault("record") == ProbeFacts.NoRecord &&
                facts.Facts().GetValueOrDefault("old-install") == "yes")
            {
                names = ServerNames.Old;
                facts = await run.ScriptAsync(target, names.Script(StepScripts.Step(StepScripts.Probe)), false,
                    SetupStep.Probe, StepLimits.Probe).ConfigureAwait(false);
            }

            probe = ProbeFacts.Read(facts, owner, context.Build);
            var root = await run.ScriptAsync(target, StepScripts.Step(StepScripts.RootCheck), true, SetupStep.Probe,
                StepLimits.Probe).ConfigureAwait(false);
            probe = probe with { RootAccess = AccessOf(root.First(StepOutput.Elevation)) };
            var taken = ProbeFacts.HasServiceUser(facts) && probe.Existing is null;
            return (probe with { Failure = ServerSupport.Refusal(probe, taken), Session = session.Id }, names);
        }
        catch (SetupFailedException failed)
        {
            return (probe with { Failure = failed.Failure }, names);
        }
    }

    private static RootAccess? AccessOf(string? elevation)
    {
        return elevation switch
        {
            RootWrapper.ElevatedRoot => RootAccess.Root,
            RootWrapper.ElevatedNoPassword => RootAccess.SudoNoPassword,
            RootWrapper.ElevatedPassword => RootAccess.SudoPassword,
            _ => null
        };
    }
}
