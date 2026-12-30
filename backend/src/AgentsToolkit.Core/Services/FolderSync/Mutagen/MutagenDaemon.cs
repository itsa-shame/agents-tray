using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.FolderSync.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     Mutagen's daemon as the backend's child (<c>mutagen daemon run</c>, S4): started with the tray's environment, its
///     output in the backend's log, stopped when the backend ends (on Windows also when it is killed: a job that ends with
///     it). A daemon left by a backend that crashed is asked to stop first, so the one running has this backend's
///     environment. Its sessions live in its data folder and resume with every new daemon.
/// </summary>
public sealed class MutagenDaemon(
    MutagenFiles files,
    IReadOnlyDictionary<string, string?> environment,
    MutagenCli cli,
    ILogger logger) : IDisposable
{
    public bool Running
    {
        get
        {
            lock (_gate)
            {
                return _process is { HasExited: false };
            }
        }
    }

    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan StopLimit = TimeSpan.FromSeconds(5);

    private readonly Lock _gate = new();
    private object? _job;
    private Process? _process;

    public void Dispose()
    {
        Stop();
    }

    /// <summary>The daemon running and answering (started when it is not).</summary>
    /// <exception cref="MutagenException"><see cref="MutagenFailureKind.Daemon" />: it did not start or does not answer.</exception>
    public void Ensure()
    {
        lock (_gate)
        {
            if (_process is { HasExited: false }) return;

            StopLeftOver();
            StartProcess();
        }

        var deadline = Stopwatch.StartNew();
        while (!cli.Answers())
        {
            if (deadline.Elapsed > AnswerLimit || !Running)
                throw new MutagenException(MutagenFailureKind.Daemon, "Mutagen's daemon does not answer.");
            Thread.Sleep(200);
        }
    }

    /// <summary>Asks the daemon to stop, and ends it when it does not.</summary>
    public void Stop()
    {
        lock (_gate)
        {
            if (_process is null) return;

            try
            {
                if (!_process.HasExited) cli.StopDaemon();
            }
            catch (MutagenException error)
            {
                logger.LogWarning("mutagen: daemon stop failed: {Message}", error.Message);
            }

            if (!_process.WaitForExit(StopLimit)) _process.Kill(true);
            _process.Dispose();
            _process = null;
            (_job as IDisposable)?.Dispose();
            _job = null;
            logger.LogInformation("mutagen: daemon stopped");
        }
    }

    /// <summary>A daemon that answers but is not this backend's child (a crashed backend's): stopped.</summary>
    private void StopLeftOver()
    {
        if (!cli.Answers()) return;

        logger.LogInformation("mutagen: a daemon of an earlier run answers; stopping it");
        try
        {
            cli.StopDaemon();
        }
        catch (MutagenException error)
        {
            logger.LogWarning("mutagen: the earlier daemon did not stop: {Message}", error.Message);
        }
    }

    private void StartProcess()
    {
        var info = new ProcessStartInfo(files.Executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = files.Root
        };
        info.ArgumentList.Add("daemon");
        info.ArgumentList.Add("run");
        ProcessEnvironment.Apply(info, environment);
        try
        {
            var process = Process.Start(info) ??
                          throw new MutagenException(MutagenFailureKind.Daemon, "Mutagen's daemon did not start.");
            if (OperatingSystem.IsWindows()) _job = InJob(process);
            process.OutputDataReceived += (_, line) => Log(line.Data);
            process.ErrorDataReceived += (_, line) => Log(line.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            _process = process;
            logger.LogInformation("mutagen: daemon started (pid {Pid}, data {Data})", process.Id, files.DataDir);
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException)
        {
            throw new MutagenException(MutagenFailureKind.Daemon, $"{files.Executable}: {error.Message}", error);
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private KillOnCloseJob? InJob(Process process)
    {
        try
        {
            var job = KillOnCloseJob.Create();
            job.Assign(process);
            return job;
        }
        catch (Win32Exception error)
        {
            logger.LogWarning(error, "mutagen: the daemon is not in a job; a killed backend would leave it running");
            return null;
        }
    }

    /// <summary>The daemon's lines: errors as warnings, the rest (a line per flush, per connection) at debug level.</summary>
    private void Log(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;

        if (line.Contains(" [E] ", StringComparison.Ordinal) || line.StartsWith("Error", StringComparison.Ordinal))
            logger.LogWarning("mutagen: {Line}", line);
        else
            logger.LogDebug("mutagen: {Line}", line);
    }
}
