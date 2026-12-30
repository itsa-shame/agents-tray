using System.Collections.Concurrent;
using System.Text;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Core.Services.ServerSetup.Abstractions;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;

/// <summary>
///     A server that is not there: each step's ssh is answered by <see cref="Answer" /> from what was sent (the command,
///     the password line and the script a wrapper got, or an archive); every call is kept, and the lines answered go to
///     the run's line handler as ssh's stdout would.
/// </summary>
internal sealed class FakeSsh : ISshRunner
{
    public Func<FakeCall, SshRun> Answer { get; set; } = _ => Ok();

    /// <summary>When set, answers instead of <see cref="Answer" /> and may wait (a step that takes its time).</summary>
    public Func<FakeCall, CancellationToken, Task<SshRun>>? AnswerAsync { get; set; }

    public IReadOnlyList<FakeCall> Calls => [.. _calls];

    private readonly ConcurrentQueue<FakeCall> _calls = new();

    public async Task<SshRun> RunAsync(ProcessStartSpec spec, Func<Stream, CancellationToken, Task>? input,
        Action<string> onLine, TimeSpan timeout, string label, Func<string, string> scrub, CancellationToken cancel)
    {
        var sent = new MemoryStream();
        if (input is not null) await input(sent, cancel);
        var call = FakeCall.Of(spec, sent.ToArray());
        _calls.Enqueue(call);
        var run = AnswerAsync is { } slow ? await slow(call, cancel) : Answer(call);
        foreach (var line in run.Lines) onLine(line);
        if (run.ExitReported) onLine(RemoteCommand.ExitMarker + run.ExitCode);
        return run with { Errors = scrub(run.Errors) };
    }

    /// <summary>A step that ran and ended with 0, printing <paramref name="lines" />.</summary>
    public static SshRun Ok(params string[] lines)
    {
        return Exit(0, "", ["agents-toolkit-step: start", .. lines]);
    }

    /// <summary>A remote command that reported its exit code.</summary>
    public static SshRun Exit(int code, string errors, params string[] lines)
    {
        return new SshRun(code, true, lines, errors, false, false);
    }

    /// <summary>ssh ended without the remote command's exit line: a refusal of ssh's own, or a lost session.</summary>
    public static SshRun Lost(int sshCode, string errors, params string[] lines)
    {
        return new SshRun(sshCode, false, lines, errors, false, false);
    }
}
