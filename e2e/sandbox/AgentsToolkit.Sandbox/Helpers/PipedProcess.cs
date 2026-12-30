using System.Diagnostics;
using AgentsToolkit.Core.Processes;

namespace AgentsToolkit.Sandbox.Helpers;

/// <summary>
///     A command an agent pipes JSON into and waits for (the status-line command): no window, its input written and
///     closed, both outputs read to the end.
/// </summary>
public static class PipedProcess
{
    /// <summary>A start of <paramref name="fileName" /> with every stream redirected; the caller adds the arguments.</summary>
    public static ProcessStartInfo StartInfo(string fileName, string workingDirectory)
    {
        return new ProcessStartInfo(fileName)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory
        };
    }

    /// <summary>What the command printed and its exit code; null when it did not start.</summary>
    /// <exception cref="OperationCanceledException">It ran longer than <paramref name="timeout" />.</exception>
    public static async Task<CommandResult?> RunAsync(ProcessStartInfo info, string input, TimeSpan timeout)
    {
        using var process = Process.Start(info);
        if (process is null) return null;

        await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var deadline = new CancellationTokenSource(timeout);
        await process.WaitForExitAsync(deadline.Token);
        return new CommandResult(process.ExitCode, await output, await errors);
    }
}
