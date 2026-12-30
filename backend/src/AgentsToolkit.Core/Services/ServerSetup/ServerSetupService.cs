using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Flows;
using AgentsToolkit.Core.Services.ServerSetup.Keys;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.ServerSetup;

/// <summary>
///     The setup service over the SSH layer (docs/remote-agents/PLAN.md, R3). A run works off the caller's thread, one
///     at a time per session, server and address; its outcome is typed, its steps go out as <see cref="Progress" />.
///     A setUp ends its session whatever its result (the password is forgotten); so does a clean through a session that
///     failed (one that succeeded keeps it for the setUp that follows in the Add flow).
/// </summary>
public sealed class ServerSetupService : IServerSetupService
{
    public event EventHandler<MachineProgress>? Progress;

    /// <summary>
    ///     When the last run ended (<see cref="DateTime.MinValue" /> before any); null while a setup, update or clean goes on:
    ///     the backend stays meanwhile, whether or not a client is connected (a client that quits does not end a run).
    /// </summary>
    public DateTime? IdleSince
    {
        get
        {
            lock (_gate)
            {
                return _runs.Count > 0 ? null : _idleSince;
            }
        }
    }

    private readonly CleanFlow _clean;
    private readonly SetupContext _context;
    private readonly Lock _gate = new();
    private readonly KeyMaker _keyMaker;
    private readonly PublicKeys _keys;
    private readonly HashSet<string> _busy = new(StringComparer.Ordinal);
    private readonly ProbeFlow _probe;
    private readonly TimeSpan? _retryPause;
    private readonly Dictionary<string, SetupRun> _runs = new(StringComparer.Ordinal);
    private DateTime _idleSince = DateTime.MinValue;
    private readonly SetUpFlow _setUp;
    private readonly UpdateFlow _update;

    /// <param name="retryPause">The pause before a lost session is tried again (shorter in the tests).</param>
    public ServerSetupService(SetupContext context, PublicKeys keys, KeyMaker keyMaker, TimeSpan? retryPause = null)
    {
        _context = context;
        _keys = keys;
        _keyMaker = keyMaker;
        _retryPause = retryPause;
        _probe = new ProbeFlow(context);
        _setUp = new SetUpFlow(context);
        _update = new UpdateFlow(context);
        _clean = new CleanFlow(context);
    }

    public HostKeyOffer HostKey(string address, int port)
    {
        return Offer(address, port, _context.Remote.ScanHostKeys(address, port));
    }

    public HostKeyOffer TrustHostKey(string address, int port, string fingerprint)
    {
        var scan = _context.Remote.ScanHostKeys(address, port);
        if (scan.Preferred is not { } key || key.Fingerprint != fingerprint) return Offer(address, port, scan);

        _context.Remote.TrustHostKey(address, port, key);
        return Offer(address, port, scan);
    }

    public IReadOnlyList<PublicKeyFile> PublicKeys()
    {
        return _keys.List();
    }

    public PublicKeyFile CreateKey()
    {
        var made = _keyMaker.Create();
        _context.Logger.LogInformation("setup: made the key pair {File}", made.IdentityFile ?? made.Path);
        return made;
    }

    public Task<MachineProbe> ProbeAsync(SetupLogin login, CancellationToken cancel = default)
    {
        return _probe.ProbeAsync(login, cancel);
    }

    public Task<MachineRunOutcome> SetUpAsync(string run, string session, SetupRequest request)
    {
        CheckRunId(run);
        if (_context.Sessions.Find(session) is not { } opened) return Task.FromResult(Expired());

        var plan = _setUp.Plan(opened, request);
        var password = opened.Ticket is { } ticket ? _context.Remote.Askpass.Answer(ticket.Reference) : null;
        return RunAsync(run, [Key("session", opened.Id), AddressKey(opened.Login.Address, opened.Login.Port)],
            password, r => _setUp.RunAsync(r, opened, plan), _ => _context.Sessions.End(session));
    }

    public Task<MachineRunOutcome> UpdateAsync(string run, string machineId)
    {
        CheckRunId(run);
        var server = Stored(machineId);
        return RunAsync(run, [Key("machine", server.Id), AddressKey(server.Endpoint!.Address, server.Endpoint.Port)],
            null, r => _update.RunAsync(r, server), null);
    }

    public Task<MachineRunOutcome> CleanAsync(string run, string? machineId, string? session, CleanData data)
    {
        CheckRunId(run);
        if (session is not null)
        {
            if (_context.Sessions.Find(session) is not { } opened) return Task.FromResult(Expired());

            var password = opened.Ticket is { } ticket ? _context.Remote.Askpass.Answer(ticket.Reference) : null;
            return RunAsync(run, [Key("session", opened.Id), AddressKey(opened.Login.Address, opened.Login.Port)],
                password, r => _clean.ThroughSessionAsync(r, opened, data, machineId),
                succeeded => { if (!succeeded) _context.Sessions.End(session); });
        }

        var server = machineId is not null
            ? Stored(machineId)
            : throw new ArgumentException("A clean names a stored server or a setup session.", nameof(machineId));
        return RunAsync(run, [Key("machine", server.Id), AddressKey(server.Endpoint!.Address, server.Endpoint.Port)],
            null, r => _clean.ThroughHelperAsync(r, server, data), null);
    }

    public void Remove(string machineId)
    {
        var server = Stored(machineId);
        _context.Store.Remove(server.Id);
        var endpoint = server.Endpoint!;
        if (!_context.Store.Servers.Items.Any(other => other.Endpoint is { } kept && kept.Address == endpoint.Address &&
                                                         kept.Port == endpoint.Port))
            _context.Remote.ForgetHostKey(endpoint.Address, endpoint.Port);
        _context.Logger.LogInformation("setup: forgot the server {Id}", server.Id);
    }

    public Machine Rename(string machineId, string name)
    {
        var server = Stored(machineId);
        var renamed = server with
        {
            Name = Machine.CheckedName(name) ?? throw new ArgumentException($"Not a machine name: {name}", nameof(name))
        };
        if (renamed.Name != server.Name) _context.Store.Save(renamed);
        _context.Logger.LogInformation("setup: renamed the server {Id}", server.Id);
        return renamed;
    }

    public bool Cancel(string run)
    {
        lock (_gate)
        {
            if (!_runs.TryGetValue(run, out var running)) return false;

            running.CancelRun();
        }

        _context.Logger.LogInformation("setup {Run}: cancelled", run);
        return true;
    }

    public void EndSession(string session)
    {
        _context.Sessions.End(session);
    }

    /// <summary>
    ///     A run off the caller's thread: registered by its id, refused as busy while another holds one of its keys, its
    ///     failure typed and reported on the step it failed in, <paramref name="after" /> called with whether it succeeded.
    /// </summary>
    private async Task<MachineRunOutcome> RunAsync(string runId, string[] keys, string? password,
        Func<SetupRun, Task<MachineRunOutcome>> body, Action<bool>? after)
    {
        var run = new SetupRun(runId, SecretScrubber.For(password), _context.Ssh, Report, _context.Logger, _retryPause);
        if (!Register(run, keys))
        {
            // The session or server another run works with stays as it is.
            run.Dispose();
            return MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.Busy, string.Join(" ", keys)));
        }

        var outcome = await OutcomeAsync(run, body).ConfigureAwait(false);
        lock (_gate)
        {
            _runs.Remove(runId);
            if (_runs.Count == 0) _idleSince = DateTime.UtcNow;
            _busy.ExceptWith(keys);
        }

        run.Dispose();
        after?.Invoke(outcome.Succeeded);
        if (outcome.Failure is { } failure)
            _context.Logger.LogWarning("setup {Run}: failed in {Step} ({Reason}): {Detail}", runId, failure.Step,
                failure.Reason, failure.Detail);
        else
            _context.Logger.LogInformation("setup {Run}: done", runId);
        return outcome;
    }

    private async Task<MachineRunOutcome> OutcomeAsync(SetupRun run, Func<SetupRun, Task<MachineRunOutcome>> body)
    {
        try
        {
            return await Task.Run(() => body(run)).ConfigureAwait(false);
        }
        catch (SetupFailedException failed)
        {
            return Failed(run, failed.Failure);
        }
        catch (OperationCanceledException) when (run.Cancel.IsCancellationRequested)
        {
            return Failed(run, new SetupFailure(SetupFailureReason.Cancelled, ""));
        }
        catch (SshException error)
        {
            return Failed(run, new SetupFailure(StepFailures.ReasonOf(error.Failure.Kind), run.Scrub(error.Failure.Detail)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _context.Logger.LogError(error, "setup {Run}: failed", run.Id);
            return Failed(run, new SetupFailure(SetupFailureReason.Failed, run.Scrub(error.Message)));
        }
    }

    private static MachineRunOutcome Failed(SetupRun run, SetupFailure failure)
    {
        run.Report(failure.Step ?? SetupStep.Probe, StepState.Failed, failure: failure);
        return MachineRunOutcome.Failed(failure);
    }

    private bool Register(SetupRun run, string[] keys)
    {
        lock (_gate)
        {
            if (_runs.ContainsKey(run.Id)) throw new ArgumentException($"A run \"{run.Id}\" is going on already.", nameof(run));
            if (keys.Any(_busy.Contains)) return false;

            _runs[run.Id] = run;
            _busy.UnionWith(keys);
            return true;
        }
    }

    private void Report(MachineProgress progress)
    {
        Progress?.Invoke(this, progress);
    }

    private HostKeyOffer Offer(string address, int port, HostKeyScan scan)
    {
        if (scan.Preferred is not { } key)
            return new HostKeyOffer(address, port, false)
            {
                Failure = new SetupFailure(StepFailures.ReasonOf(scan.ProblemKind ?? SshFailureKind.Failed), scan.Problem ?? "")
            };

        return new HostKeyOffer(address, port, _context.Remote.IsTrusted(address, port, key))
            { KeyType = key.Type, Fingerprint = key.Fingerprint };
    }

    private Machine Stored(string machineId)
    {
        return _context.Store.Servers.Find(machineId) is { Endpoint: not null } server
            ? server
            : throw new ArgumentException($"No server \"{machineId}\" is set up.", nameof(machineId));
    }

    private static void CheckRunId(string run)
    {
        if (!RunIds.IsRunId(run)) throw new ArgumentException($"Not a run id: {run}", nameof(run));
    }

    private static MachineRunOutcome Expired()
    {
        return MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.SessionExpired, ""));
    }

    private static string Key(string kind, string id)
    {
        return kind + ":" + id;
    }

    private static string AddressKey(string address, int port)
    {
        return Key("address", $"{address.ToLowerInvariant()}:{port}");
    }
}
