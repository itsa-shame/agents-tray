namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Watches a real server while a run goes (docs/remote-agents/PLAN.md, R3's real-system run): every few seconds, as
///     root, the jobs of both job folders (pid, status, cgroup, audit session), the transient units of the system and of
///     the service user's manager, and the service user's linger, state and manager; each line it has not seen yet goes
///     to the log, and to <see cref="Seen" />. <see cref="PauseAsync" /> waits for a look under way and holds the next
///     one, so a test can kill this process's ssh children knowing none of them is the watch's.
/// </summary>
internal sealed class JobWatch : IAsyncDisposable
{
    private const string Script =
        """
        for f in /run/agents-toolkit-remote/jobs/*.pid /home/agents-toolkit/.local/lib/agents-toolkit/jobs/*.pid; do
          [ -f "$f" ] || continue
          b=${f%.pid}; pid=$(cat "$f"); st=$(cat "$b.status" 2>/dev/null)
          if kill -0 "$pid" 2>/dev/null; then
            echo "job ${b##*/} pid=$pid status=$st cgroup=$(sed -n 's/^0:://p' "/proc/$pid/cgroup") sessionid=$(cat "/proc/$pid/sessionid")"
          else
            echo "job ${b##*/} pid=$pid status=$st (not running)"
          fi
        done
        systemctl list-units --all --no-legend --plain 'agents-toolkit-*' | awk '{print "system-unit", $1, $3, $4}'
        if u=$(id -u agents-toolkit 2>/dev/null); then
          if [ -d "/run/user/$u" ]; then
            runuser -u agents-toolkit -- env XDG_RUNTIME_DIR="/run/user/$u" systemctl --user list-units --all --no-legend --plain 'agents-toolkit-*' 2>&1 |
              awk '{print "user-unit", $1, $3, $4}'
          fi
          echo "service-user uid=$u linger=$(loginctl show-user agents-toolkit -p Linger --value 2>/dev/null) state=$(loginctl show-user agents-toolkit -p State --value 2>/dev/null) manager=$(systemctl is-active "user@$u.service") runtime=$(test -d "/run/user/$u" && echo yes || echo no)"
        fi
        true
        """;

    private static readonly TimeSpan Every = TimeSpan.FromSeconds(3);

    public IReadOnlyCollection<string> Seen
    {
        get
        {
            lock (_seen)
            {
                return [.. _seen];
            }
        }
    }

    private readonly CancellationTokenSource _end = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly RunLog _log;
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly ITestServer _server;
    private readonly Task _watching;
    private string? _lastProblem;

    private JobWatch(ITestServer server, RunLog log)
    {
        _server = server;
        _log = log;
        _watching = Task.Run(WatchAsync);
    }

    public async ValueTask DisposeAsync()
    {
        await _end.CancelAsync();
        await _watching;
        _end.Dispose();
        _gate.Dispose();
    }

    public static JobWatch Start(ITestServer server, RunLog log)
    {
        return new JobWatch(server, log);
    }

    /// <summary>Waits for a look under way to end and holds the next one until <see cref="Resume" />.</summary>
    public Task PauseAsync()
    {
        return _gate.WaitAsync();
    }

    public void Resume()
    {
        _gate.Release();
    }

    private async Task WatchAsync()
    {
        while (!_end.IsCancellationRequested)
        {
            try
            {
                await _gate.WaitAsync(_end.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                await LookAsync();
            }
            finally
            {
                _gate.Release();
            }

            try
            {
                await Task.Delay(Every, _end.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task LookAsync()
    {
        try
        {
            var text = await _server.RunAsync(Script.ReplaceLineEndings("\n"));
            foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                bool added;
                lock (_seen)
                {
                    added = _seen.Add(line);
                }

                if (added) _log.Line("watch: " + line);
            }

            _lastProblem = null;
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            // The look's own session lost (a terminate-user of the setup login, say): said once, tried again.
            var first = problem.Message.Split('\n')[0];
            if (first != _lastProblem) _log.Line("watch: no look: " + first);
            _lastProblem = first;
        }
    }
}
