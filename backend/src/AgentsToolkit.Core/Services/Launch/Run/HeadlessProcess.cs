using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Launch.Run;

/// <summary>
///     An agent's process without a terminal: the prompt on its standard input, its output collected. Cancelled, it ends
///     with everything it started; on Windows also when the backend itself is killed.
/// </summary>
public static class HeadlessProcess
{
    /// <summary>More output than this is no answer any more: the run fails.</summary>
    private const int MaxOutput = 64 * 1024 * 1024;

    private const int ErrorTail = 2000;

    private static readonly UTF8Encoding Utf8 = new(false);

    /// <param name="started">Told the process's id.</param>
    /// <exception cref="Win32Exception">The agent did not start.</exception>
    /// <exception cref="OperationCanceledException">Stopped.</exception>
    /// <exception cref="InvalidDataException">It wrote too much.</exception>
    public static async Task<HeadlessOutput> RunAsync(ProcessStartSpec spec, string input, Action<int> started,
        CancellationToken cancel)
    {
        using var job = OperatingSystem.IsWindows() ? KillOnCloseJob.Create() : null;
        using var process = Process.Start(InfoFor(spec)) ?? throw new Win32Exception($"{spec.FileName} did not start.");
        if (OperatingSystem.IsWindows()) job!.Assign(process);
        started(process.Id);
        try
        {
            var output = ReadAsync(process.StandardOutput, cancel);
            var error = ReadTailAsync(process.StandardError, cancel);
            await WriteAsync(process, input, cancel).ConfigureAwait(false);
            var text = await output.ConfigureAwait(false);
            await process.WaitForExitAsync(cancel).ConfigureAwait(false);
            return new HeadlessOutput(process.ExitCode, text, await error.ConfigureAwait(false));
        }
        catch
        {
            End(process);
            throw;
        }
    }

    private static ProcessStartInfo InfoFor(ProcessStartSpec spec)
    {
        var info = new ProcessStartInfo(spec.FileName)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = spec.WorkingDirectory ?? "",
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = Utf8, StandardOutputEncoding = Utf8, StandardErrorEncoding = Utf8
        };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);
        ProcessEnvironment.Remove(info, ClaudeCommand.VariablesToDrop(Host.Current, info.Environment.Keys.ToList()));
        ProcessEnvironment.Apply(info, spec.Environment);
        // No login shell here: an npm launcher finds its node beside itself.
        if (!OperatingSystem.IsWindows() && Path.GetDirectoryName(spec.FileName) is { Length: > 0 } folder)
            info.Environment["PATH"] = $"{folder}:{info.Environment["PATH"]}";
        return info;
    }

    private static async Task WriteAsync(Process process, string input, CancellationToken cancel)
    {
        try
        {
            await process.StandardInput.WriteAsync(input.AsMemory(), cancel).ConfigureAwait(false);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // It ended before it read the prompt; its output and exit code say why.
        }
    }

    private static async Task<string> ReadAsync(StreamReader reader, CancellationToken cancel)
    {
        var text = new StringBuilder();
        var buffer = new char[8192];
        int read;
        while ((read = await reader.ReadAsync(buffer, cancel).ConfigureAwait(false)) > 0)
        {
            text.Append(buffer, 0, read);
            if (text.Length > MaxOutput) throw new InvalidDataException("The agent wrote too much output.");
        }

        return text.ToString();
    }

    private static async Task<string> ReadTailAsync(StreamReader reader, CancellationToken cancel)
    {
        var tail = new StringBuilder();
        var buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer, cancel).ConfigureAwait(false)) > 0)
        {
            tail.Append(buffer, 0, read);
            if (tail.Length > ErrorTail) tail.Remove(0, tail.Length - ErrorTail);
        }

        return tail.ToString().Trim();
    }

    private static void End(Process process)
    {
        try
        {
            process.Kill(true);
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception or AggregateException)
        {
            // Gone already, or a child that ends with the job.
        }
    }
}
