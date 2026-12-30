using System.Diagnostics;
using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Sandbox.Services.Tmux.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Tmux;

/// <summary>
///     What keeps one session of the tmux stand-in, as tmux's server keeps a pane: a process of its own (the stand-in run
///     with <see cref="Switch" />, which no tmux command line has) that starts the session's program, appends everything
///     it prints to the session's screen file, passes what is typed into the session to its input, and ends the session
///     when the program ends.
/// </summary>
public sealed class TmuxSessionHost(TmuxStore store, string name, ILogger logger)
{
    public const string Switch = "--sandbox-session-host";

    private static readonly TimeSpan InputPoll = TimeSpan.FromMilliseconds(100);

    public async Task<int> RunAsync()
    {
        TmuxStart? start;
        try
        {
            start = JsonSerializer.Deserialize<TmuxStart>(SharedFile.ReadAllText(store.StartFile(name)),
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            logger.LogError("tmux: session {Name} has nothing to start: {Message}", name, error.Message);
            return 1;
        }

        if (start is null) return 1;

        var info = new ProcessStartInfo(start.File)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, WorkingDirectory = start.Folder
        };
        foreach (var argument in start.Arguments) info.ArgumentList.Add(argument);
        info.Environment.Clear();
        foreach (var (key, value) in start.Environment)
            if (value is not null)
                info.Environment[key] = value;

        Process program;
        try
        {
            program = Process.Start(info) ?? throw new System.ComponentModel.Win32Exception($"{start.File} did not start");
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            File.AppendAllText(store.ScreenFile(name), $"{start.File}: {error.Message}\n");
            store.Ended(name, 127);
            return 127;
        }

        using (program)
        {
            store.Started(name, program.Id);
            logger.LogDebug("tmux: session {Name} runs {File} (pid {Pid})", name, start.File, program.Id);
            using var screen = new FileStream(store.ScreenFile(name), FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            var gate = new Lock();
            var output = CopyAsync(program.StandardOutput.BaseStream, screen, gate);
            var errors = CopyAsync(program.StandardError.BaseStream, screen, gate);
            using var stop = new CancellationTokenSource();
            var input = FeedAsync(program.StandardInput.BaseStream, stop.Token);
            await program.WaitForExitAsync();
            await Task.WhenAll(output, errors).WaitAsync(TimeSpan.FromSeconds(5)).ContinueWith(_ => { });
            await stop.CancelAsync();
            await input.ContinueWith(_ => { });
            store.Ended(name, program.ExitCode);
            logger.LogDebug("tmux: session {Name} ended with {Code}", name, program.ExitCode);
            return 0;
        }
    }

    private static async Task CopyAsync(Stream from, Stream to, Lock gate)
    {
        var buffer = new byte[8192];
        try
        {
            while (await from.ReadAsync(buffer) is var count and > 0)
                lock (gate)
                {
                    to.Write(buffer, 0, count);
                    to.Flush();
                }
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException)
        {
            // The program ended.
        }
    }

    /// <summary>What is appended to the input file, passed on as it comes.</summary>
    private async Task FeedAsync(Stream input, CancellationToken stop)
    {
        long offset = 0;
        var file = store.InputFile(name);
        try
        {
            while (!stop.IsCancellationRequested)
            {
                if (File.Exists(file))
                {
                    await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    if (stream.Length > offset)
                    {
                        stream.Seek(offset, SeekOrigin.Begin);
                        await stream.CopyToAsync(input, stop);
                        await input.FlushAsync(stop);
                        offset = stream.Length;
                    }
                }

                await Task.Delay(InputPoll, stop);
            }
        }
        catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The program ended or stopped reading.
        }
    }
}
