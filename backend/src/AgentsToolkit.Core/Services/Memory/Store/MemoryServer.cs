using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Memory;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Memory.Store;

/// <summary>
///     The store's server as the backend's child (<c>ai-memory serve --transport http</c> on a loopback port;
///     docs/shared-memory/PLAN.md, decision 1): started with the tray's environment, its output in the backend's log,
///     ended when the backend ends (on Windows also when it is killed: a job that ends with it). The store has no stop
///     command; its index is a SQLite database in WAL mode, which an ended process leaves consistent.
/// </summary>
public sealed class MemoryServer(MemoryFiles files, ILogger logger) : IDisposable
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

    /// <summary>The server ended without <see cref="Stop" />: it failed, or something ended it.</summary>
    public event EventHandler? Exited;

    private static readonly TimeSpan StopLimit = TimeSpan.FromSeconds(5);

    private readonly Lock _gate = new();
    private object? _job;
    private Process? _process;

    public void Dispose()
    {
        Stop();
    }

    /// <summary>Starts the server on <paramref name="port" />; one that runs already stays.</summary>
    /// <exception cref="MemoryException"><see cref="MemoryProblem.Start" />: the program did not start.</exception>
    public void Start(int port)
    {
        Process? ended;
        lock (_gate)
        {
            if (_process is { HasExited: false }) return;

            ended = _process;
            _process = null;
        }

        // Never under the gate: a process raises Exited under a lock of its own, and that handler takes the gate.
        ended?.Dispose();
        var (process, job) = Launch(port);
        lock (_gate)
        {
            _process = process;
            _job = job;
        }

        logger.LogInformation("memory: store started (pid {Pid}, port {Port}, data {Data})", process.Id, port,
            files.DataDir);
    }

    public void Stop()
    {
        Process? process;
        object? job;
        lock (_gate)
        {
            process = _process;
            job = _job;
            _process = null;
            _job = null;
        }

        if (process is null) return;

        // The process is the store's no more, so its Exited is not taken for an end by itself; and nothing here runs
        // under the gate (see Start).
        try
        {
            if (!process.HasExited)
            {
                process.Kill(true);
                process.WaitForExit(StopLimit);
            }
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception)
        {
            logger.LogWarning("memory: the store did not end: {Message}", error.Message);
        }

        process.Dispose();
        (job as IDisposable)?.Dispose();
        logger.LogInformation("memory: store stopped");
    }

    private (Process Process, object? Job) Launch(int port)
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
        foreach (var argument in (string[])
                 [
                     "--data-dir", files.DataDir, "serve", "--transport", "http", "--bind",
                     "127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture),
                     // The read-only JSON API the memory browser reads, behind the same token (MemoryStoreReader).
                     "--enable-api"
                 ])
            info.ArgumentList.Add(argument);
        ProcessEnvironment.Apply(info, MemoryVariables.ForServer(files));
        try
        {
            var process = Process.Start(info) ??
                          throw new MemoryException(MemoryProblem.Start, "The store did not start.");
            var job = OperatingSystem.IsWindows() ? InJob(process) : null;
            process.EnableRaisingEvents = true;
            process.Exited += (_, _) => OnExited(process);
            process.OutputDataReceived += (_, line) => Log(line.Data);
            process.ErrorDataReceived += (_, line) => Log(line.Data);
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return (process, job);
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException)
        {
            throw new MemoryException(MemoryProblem.Start, $"{files.Executable}: {error.Message}", error);
        }
    }

    /// <summary>A process that is still the store's ended: one <see cref="Stop" /> took away says nothing.</summary>
    private void OnExited(Process process)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(process, _process)) return;
        }

        logger.LogWarning("memory: the store ended by itself");
        Exited?.Invoke(this, EventArgs.Empty);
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
            logger.LogWarning(error, "memory: the store is not in a job; a killed backend would leave it running");
            return null;
        }
    }

    /// <summary>The store's lines: warnings and errors as warnings, the rest at debug level.</summary>
    private void Log(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;

        if (line.Contains(" WARN ", StringComparison.Ordinal) || line.Contains("ERROR", StringComparison.Ordinal))
            logger.LogWarning("memory: {Line}", line);
        else
            logger.LogDebug("memory: {Line}", line);
    }
}
