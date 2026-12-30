using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Launch.Helpers;

/// <summary>Starts terminals and file managers without waiting for them.</summary>
/// <param name="start">Starts a terminal in place of the system (tests record it); null = the system.</param>
public sealed class ProcessLauncher(HostOs os, ILogger<ProcessLauncher> logger,
    Func<ProcessStartSpec, string?>? start = null)
{
    /// <summary>Returns the error message, or null when the process started.</summary>
    public string? Start(ProcessStartSpec spec)
    {
        if (start is not null) return start(spec);

        try
        {
            Process.Start(Info(spec))?.Dispose();
            logger.LogInformation("started {Program} with {ArgumentCount} arguments", Path.GetFileName(spec.FileName),
                spec.Arguments.Count);
            return null;
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException
                                          or PlatformNotSupportedException)
        {
            logger.LogError(error, "start: {Program}", spec.FileName);
            return error.Message;
        }
    }

    /// <summary>
    ///     Starts a helper that ends on its own once it has handed the work on (macOS's osascript, which asks Terminal to run
    ///     the command) and, off the UI thread, passes its exit code and output to <paramref name="failed" /> when it ends
    ///     with an error. Never for a terminal itself: it would hold the pipes for the agent's whole life. Returns the error
    ///     message, or null when the process started.
    /// </summary>
    public string? StartWatched(ProcessStartSpec spec, Action<CommandResult> failed)
    {
        if (start is not null) return start(spec);

        var info = Info(spec);
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        Process? process;
        try
        {
            process = Process.Start(info);
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException
                                          or PlatformNotSupportedException)
        {
            logger.LogError(error, "start: {Program}", spec.FileName);
            return error.Message;
        }

        if (process is null) return $"{spec.FileName} did not start";

        var name = Path.GetFileName(spec.FileName);
        logger.LogInformation("started {Program} with {ArgumentCount} arguments, watching its end", name,
            spec.Arguments.Count);
        _ = Task.Run(() => WatchAsync(process, name, failed));
        return null;
    }

    private async Task WatchAsync(Process process, string name, Action<CommandResult> failed)
    {
        using (process)
        {
            CommandResult result;
            try
            {
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync().ConfigureAwait(false);
                result = new CommandResult(process.ExitCode, await output.ConfigureAwait(false),
                    await error.ConfigureAwait(false));
            }
            catch (Exception error) when (error is InvalidOperationException or IOException)
            {
                logger.LogError(error, "{Program}: could not follow it to its end", name);
                return;
            }

            if (result.Succeeded) return;

            logger.LogError("{Program} ended with {ExitCode}: {Error}", name, result.ExitCode, result.Error.Trim());
            failed(result);
        }
    }

    private ProcessStartInfo Info(ProcessStartSpec spec)
    {
        var info = new ProcessStartInfo(Machine.Current.Program(spec.FileName))
            { UseShellExecute = false, WorkingDirectory = spec.WorkingDirectory ?? "" };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);

        // Windows Terminal hands this environment to the new tab; a parent Claude session's markers must not travel along.
        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(os, info.Environment.Keys.ToList()));
        ProcessEnvironment.Apply(info, spec.Environment);
        return info;
    }
}