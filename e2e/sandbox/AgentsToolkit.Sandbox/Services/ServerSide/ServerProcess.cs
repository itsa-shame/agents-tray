using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Sandbox.Services.Ssh;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.ServerSide;

/// <summary>
///     A program run on a fake server for an ssh session (a relay, a server terminal's command, git's pack programs):
///     the session's stdin into it until either ends, its stdout (through a filter, if any) and stderr back, its exit code
///     as the session's; when the scenario cuts the connection the program is ended and ssh says the server stopped
///     answering.
/// </summary>
public static class ServerProcess
{
    /// <param name="copyOutput">Copies the program's stdout to the session's (a relay's filter); null: as it is.</param>
    public static async Task<int> RunAsync(ServerSession session, string file, IReadOnlyList<string> arguments,
        IReadOnlyDictionary<string, string?> environment, string folder,
        Func<Stream, Stream, CancellationToken, Task>? copyOutput = null)
    {
        var info = new ProcessStartInfo(file)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, WorkingDirectory = folder
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        info.Environment.Clear();
        foreach (var (name, value) in environment)
            if (value is not null)
                info.Environment[name] = value;

        Process process;
        try
        {
            process = Process.Start(info) ?? throw new Win32Exception($"{file} did not start");
        }
        catch (Win32Exception error)
        {
            session.Logger.LogDebug(error, "server: {File} did not start", file);
            session.Error(SshMessages.NotFound(file));
            return SshMessages.CommandNotFound;
        }

        using (process)
        {
            _ = Task.Run(() => PumpInputAsync(session.Input, process.StandardInput.BaseStream));
            var output = (copyOutput ?? CopyAsync)(process.StandardOutput.BaseStream, session.Output, session.Cut);
            var errors = CopyAsync(process.StandardError.BaseStream, session.Errors, session.Cut);
            try
            {
                await process.WaitForExitAsync(session.Cut);
                await Task.WhenAll(output, errors).WaitAsync(TimeSpan.FromSeconds(5));
                return process.ExitCode;
            }
            catch (OperationCanceledException)
            {
                process.Kill(true);
                session.Error(SshMessages.NotResponding(session.Settings.HostName));
                return SshMessages.Failure;
            }
            catch (TimeoutException)
            {
                return process.ExitCode;
            }
        }
    }

    /// <summary>Bytes as they come, each chunk flushed (a protocol's lines must not wait in a buffer).</summary>
    public static async Task CopyAsync(Stream from, Stream to, CancellationToken cancel)
    {
        var buffer = new byte[16384];
        try
        {
            while (await from.ReadAsync(buffer, cancel) is var count and > 0)
            {
                await to.WriteAsync(buffer.AsMemory(0, count), cancel);
                await to.FlushAsync(cancel);
            }
        }
        catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // One side closed or the connection was cut: the copy ends with it.
        }
    }

    private static async Task PumpInputAsync(Stream from, Stream to)
    {
        await CopyAsync(from, to, CancellationToken.None);
        try
        {
            to.Close();
        }
        catch (IOException)
        {
            // The program had ended.
        }
    }
}
