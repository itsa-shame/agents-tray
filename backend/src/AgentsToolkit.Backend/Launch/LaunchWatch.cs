using System.Collections.Immutable;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Launch;

/// <summary>
///     The launches the clients wait on until their agent opened: a launch settles when a runner of it attaches (an IDE
///     launch's by its launch id; a terminal's, which carries none, by agent, subscription and folder, the oldest launch
///     first), when its IDE launch was dropped, or when its time is up. A runner that attached just before its launch was
///     watched (the answer to <c>launch.launch</c> and the attach race) settles it at once.
/// </summary>
internal sealed class LaunchWatch(
    HostOs os,
    TimeProvider clock,
    ILogger<LaunchWatch> logger,
    TimeSpan? terminalTime = null,
    TimeSpan? ideTime = null) : IDisposable
{
    /// <summary>How long a terminal launch may take until its runner attaches.</summary>
    public static readonly TimeSpan TerminalTime = TimeSpan.FromMinutes(1);

    /// <summary>An IDE launch: the helpers' pick-up time, and a little more for the runner in the IDE's terminal.</summary>
    public static readonly TimeSpan IdeTime = IdeLaunchPasses.PickUpTime + TimeSpan.FromSeconds(30);

    /// <summary>How long an attach that settled nothing may still settle a launch watched right after it.</summary>
    private static readonly TimeSpan EarlyAttachTime = TimeSpan.FromSeconds(15);

    private readonly Lock _gate = new();
    private ImmutableList<Attached> _early = [];
    private ImmutableList<Pending> _pending = [];

    /// <summary>Raised off the caller's thread too (a timer).</summary>
    public event Action<LaunchSettled>? Settled;

    public void Dispose()
    {
        ImmutableList<Pending> pending;
        lock (_gate)
        {
            pending = _pending;
            _pending = [];
        }

        foreach (var launch in pending) launch.Timer.Dispose();
    }

    /// <summary>
    ///     Watches a launch answered as started; its id is <paramref name="launchId" /> (an IDE launch's) or a new one.
    /// </summary>
    public string Watch(LaunchRequest request, string? launchId)
    {
        var id = launchId ?? IdeLaunchPasses.NewId();
        var key = new LaunchKey(request.Agent, request.AccountId, Folder(request.Folder));
        var time = launchId is null ? terminalTime ?? TerminalTime : ideTime ?? IdeTime;
        var timer = clock.CreateTimer(_ => Settle(id, LaunchSettlement.TimedOut), null, Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
        bool early;
        lock (_gate)
        {
            _pending = _pending.Add(new Pending(id, launchId is not null, key, timer));
            early = TakeEarly(id, key);
        }

        // Started only once the launch is in the list, so a short time cannot fire before it.
        timer.Change(time, Timeout.InfiniteTimeSpan);

        if (early) Settle(id, LaunchSettlement.Opened);
        return id;
    }

    /// <summary>A runner attached: the launch it came from has opened.</summary>
    public void RunnerAttached(RunnerAttach runner)
    {
        var key = new LaunchKey(runner.Agent, runner.AccountId, Folder(runner.Folder));
        Pending? match;
        lock (_gate)
        {
            match = runner.Launch is { } launch
                ? _pending.FirstOrDefault(pending => pending.Id == launch)
                : _pending.FirstOrDefault(pending => !pending.InIde && Same(pending.Key, key));
            if (match is null)
            {
                var now = clock.GetUtcNow();
                _early = _early.RemoveAll(attached => now - attached.At > EarlyAttachTime)
                    .Add(new Attached(runner.Launch, key, now));
            }
        }

        if (match is not null) Settle(match.Id, LaunchSettlement.Opened);
    }

    /// <summary>An IDE launch was withdrawn (no helper picked it up, or the helper refused or failed it).</summary>
    public void Dropped(string? launchId)
    {
        if (launchId is not null) Settle(launchId, LaunchSettlement.Dropped);
    }

    /// <summary>A launch the client gave up before its agent opened: it settles as dropped; false when it is not watched.</summary>
    public bool Cancel(string launchId)
    {
        return Settle(launchId, LaunchSettlement.Dropped);
    }

    private bool Settle(string id, LaunchSettlement settlement)
    {
        Pending? done;
        lock (_gate)
        {
            done = _pending.FirstOrDefault(pending => pending.Id == id);
            if (done is null) return false;
            _pending = _pending.Remove(done);
        }

        done.Timer.Dispose();
        logger.LogInformation("launch: {Id} {Settlement}", id, settlement);
        Settled?.Invoke(new LaunchSettled(id, settlement));
        return true;
    }

    /// <summary>An early attach of this launch, taken out (call under the gate).</summary>
    private bool TakeEarly(string id, LaunchKey key)
    {
        var now = clock.GetUtcNow();
        var fresh = _early.RemoveAll(attached => now - attached.At > EarlyAttachTime);
        var match = fresh.FirstOrDefault(attached => attached.Launch == id) ??
                    fresh.FirstOrDefault(attached => attached.Launch is null && Same(attached.Key, key));
        _early = match is null ? fresh : fresh.Remove(match);
        return match is not null;
    }

    /// <summary>
    ///     The same launch: agent, subscription and folder. A runner reports the folder it runs in by its real path (a
    ///     shell's working folder through a link, macOS's <c>/tmp</c>), so folders are compared by their real paths too.
    /// </summary>
    private bool Same(LaunchKey a, LaunchKey b)
    {
        return a.Agent == b.Agent && a.AccountId == b.AccountId && RealPath.Same(a.Folder, b.Folder, os);
    }

    /// <summary>A folder as launches and runners are compared: no trailing separator; on Windows backslashes only.</summary>
    private string Folder(string folder)
    {
        var plain = os == HostOs.Windows ? folder.Replace('/', '\\') : folder;
        var trimmed = plain.TrimEnd('\\', '/');
        return trimmed.Length == 0 || trimmed.EndsWith(':') ? plain : trimmed;
    }

    private sealed record LaunchKey(AgentKind Agent, string AccountId, string Folder);

    private sealed record Pending(string Id, bool InIde, LaunchKey Key, ITimer Timer);

    private sealed record Attached(string? Launch, LaunchKey Key, DateTimeOffset At);
}
