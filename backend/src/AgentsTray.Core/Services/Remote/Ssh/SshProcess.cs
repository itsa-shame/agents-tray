using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Remote.Ssh;

/// <summary>
///     An <c>ssh</c> child that carries a channel: no window, its stdin and stdout the channel's two directions, its
///     stderr kept (the last lines) and logged. It always ends: disposing closes its stdin (ssh then ends the remote
///     command and exits) and kills it when it has not exited after the kill timeout, since the Windows client has been
///     seen spinning or crashing at exit when its stdin closed early (docs/remote-agents/PLAN.md, Limits and risks).
/// </summary>
public sealed class SshProcess : IAsyncDisposable
{
    public int Id { get; }

    /// <summary>What the server sends: ssh's stdout.</summary>
    public Stream Output { get; }

    /// <summary>What goes to the server: ssh's stdin.</summary>
    public Stream Input { get; }

    /// <summary>Ends with ssh's exit code (-1 when it could not be read).</summary>
    public Task<int> Exited { get; }

    /// <summary>ssh's last lines on stderr.</summary>
    public string Errors
    {
        get
        {
            lock (_gate)
            {
                return string.Join('\n', _errors);
            }
        }
    }

    private const int KeptErrorLines = 40;

    /// <summary>How long a finished command's ssh has to exit once its input closed (it has exited by then).</summary>
    private static readonly TimeSpan RemoteKillAfter = TimeSpan.FromSeconds(3);

    private readonly Queue<string> _errors = new();
    private readonly Lock _gate = new();
    private readonly TimeSpan _killAfter;
    private readonly string _label;
    private readonly ILogger _logger;
    private readonly Process _process;
    private int _disposed;

    private SshProcess(Process process, TimeSpan killAfter, string label, ILogger logger)
    {
        _process = process;
        _killAfter = killAfter;
        _label = label;
        _logger = logger;
        Id = process.Id;
        // Read and written as streams, they stay this object's to close: Process.Dispose leaves them open.
        Output = process.StandardOutput.BaseStream;
        Input = process.StandardInput.BaseStream;
        process.ErrorDataReceived += (_, e) => OnError(e.Data);
        process.BeginErrorReadLine();
        Exited = ExitCodeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 1) return;

        Close(Input);
        if (!await ExitedWithin(_killAfter).ConfigureAwait(false))
        {
            _logger.LogWarning("ssh {Label}: pid {Pid} did not exit {Seconds} s after its input closed; killing it",
                _label, Id, _killAfter.TotalSeconds);
            Kill();
            await ExitedWithin(_killAfter).ConfigureAwait(false);
        }

        Close(Output);
        _process.Dispose();
    }

    /// <summary>Starts ssh with redirected stdio and no window.</summary>
    /// <param name="label">What the log calls it (the machine's id).</param>
    /// <exception cref="SshException">ssh could not be started.</exception>
    public static SshProcess Start(ProcessStartSpec spec, TimeSpan killAfter, string label, ILogger logger)
    {
        var info = new ProcessStartInfo(spec.FileName)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = spec.WorkingDirectory ?? ""
        };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);
        ProcessEnvironment.Apply(info, spec.Environment);

        try
        {
            var process = Process.Start(info) ??
                          throw new SshException(new SshFailure(SshFailureKind.Failed, "ssh did not start."));
            logger.LogInformation("ssh {Label}: started pid {Pid}", label, process.Id);
            return new SshProcess(process, killAfter, label, logger);
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException)
        {
            throw new SshException(new SshFailure(SshFailureKind.SshMissing, $"ssh did not start: {error.Message}"),
                error);
        }
    }

    /// <summary>
    ///     A command's ssh run to its end: stdout read whole, stdin kept open until ssh has exited, killed after
    ///     <paramref name="timeout" />. The result is ssh's exit code (the remote command's, or 255 for ssh's own
    ///     failures), its stdout and its last lines on stderr; for a reporting command
    ///     (<see cref="RemoteCommand.Reporting" />) the exit code its output names, since the Windows client sometimes
    ///     crashes at exit once the session ended and its own code is lost then.
    /// </summary>
    /// <exception cref="SshException">ssh could not be started.</exception>
    public static async Task<CommandResult> RunAsync(ProcessStartSpec spec, TimeSpan timeout, string label,
        ILogger logger, CancellationToken cancel = default)
    {
        var process = Start(spec, RemoteKillAfter, label, logger);
        await using (process.ConfigureAwait(false))
        {
            using var reader = new StreamReader(process.Output, Encoding.UTF8, false, 4096, true);
            var output = reader.ReadToEndAsync(cancel);
            if (await Task.WhenAny(process.Exited, Task.Delay(timeout, cancel)).ConfigureAwait(false) != process.Exited)
            {
                logger.LogWarning("ssh {Label}: pid {Pid} did not finish within {Seconds} s; killing it", label,
                    process.Id, timeout.TotalSeconds);
                process.Kill();
                return CommandResult.NotStarted($"ssh did not finish within {timeout.TotalSeconds:0} s.");
            }

            return RemoteExit.Read(new CommandResult(await process.Exited.ConfigureAwait(false),
                await output.ConfigureAwait(false), process.Errors));
        }
    }

    /// <summary>The channel as one stream: reads what the server sends, writes to it; disposing it ends ssh.</summary>
    public Stream AsStream()
    {
        return new SshProcessStream(this);
    }

    /// <summary>Why ssh ended, from its exit code and its last lines (after <see cref="Exited" />).</summary>
    public SshFailure Failure(int exitCode)
    {
        return SshFailures.Classify(exitCode, Errors);
    }

    private async Task<int> ExitCodeAsync()
    {
        try
        {
            await _process.WaitForExitAsync().ConfigureAwait(false);
            return _process.ExitCode;
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception)
        {
            return -1;
        }
    }

    private async Task<bool> ExitedWithin(TimeSpan wait)
    {
        return await Task.WhenAny(Exited, Task.Delay(wait)).ConfigureAwait(false) == Exited;
    }

    private static void Close(Stream stream)
    {
        try
        {
            stream.Dispose();
        }
        catch (IOException)
        {
            // ssh has gone and its end of the pipe with it.
        }
    }

    private void Kill()
    {
        try
        {
            _process.Kill(true);
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            _logger.LogWarning(error, "ssh {Label}: pid {Pid} could not be killed", _label, Id);
        }
    }

    private void OnError(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;

        lock (_gate)
        {
            _errors.Enqueue(line);
            while (_errors.Count > KeptErrorLines) _errors.Dequeue();
        }

        _logger.LogInformation("ssh {Label}: {Line}", _label, line);
    }
}
