using System.Diagnostics;
using System.Text;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A terminal the backend would have opened for a server (wt, a Linux terminal, osascript around
///     <c>ssh -F … -t agents-toolkit-&lt;id&gt; -- &lt;command&gt;</c>), run here without a window: the same ssh with the same
///     command, the command given its terminal on the server by script(1) (Windows' ssh cannot force one while its own
///     input is a pipe, as it is here), the test's lines typed into it, its output kept.
/// </summary>
internal static class ServerTerminal
{
    /// <summary>The ssh command inside a recorded terminal: ssh's path and its arguments as the backend gave them.</summary>
    public static (string Ssh, IReadOnlyList<string> Arguments) SshOf(ProcessStartSpec terminal)
    {
        var words = new List<string> { terminal.FileName };
        words.AddRange(terminal.Arguments);
        var start = words.FindIndex(word =>
            Path.GetFileNameWithoutExtension(word).Equals("ssh", StringComparison.OrdinalIgnoreCase));
        if (start < 0) throw new InvalidOperationException("no ssh in " + string.Join(' ', words));

        var rest = words.Skip(start + 1).ToList();
        // On Windows the terminal runs the CLI's `ssh [--keep] -- <ssh's arguments>`: ssh's own arguments follow its --.
        if (rest.Count > 0 && rest[0] == "--keep") rest.RemoveAt(0);
        return rest.Count > 0 && rest[0] == "--"
            ? (SshExecutable.Find("ssh") ?? "ssh", rest.Skip(1).ToList())
            : (words[start], rest);
    }

    /// <summary>
    ///     The backend's ssh arguments run without a local terminal: <c>-t</c> becomes <c>-T</c>, and the command after
    ///     <c>--</c> runs in script(1), which gives it a terminal on the server.
    /// </summary>
    public static IReadOnlyList<string> WithServerTerminal(IReadOnlyList<string> arguments)
    {
        var separator = arguments.ToList().IndexOf("--");
        if (separator < 0 || separator != arguments.Count - 2)
            throw new InvalidOperationException("no command after -- in " + string.Join(' ', arguments));

        var command = arguments[^1];
        return
        [
            .. arguments.Take(separator).Select(word => word == "-t" ? "-T" : word), "--",
            "exec script -qefc " + Domain.Processes.ShellQuote.Posix(command) + " /dev/null"
        ];
    }

    /// <summary>
    ///     Runs it to its end (at most <paramref name="limit" />): each of <paramref name="lines" /> typed once
    ///     <paramref name="after" /> appears in the output (or at once without it), then Enter now and then, as a person
    ///     closing the window would. Its output, whatever ssh's exit code (Windows' ssh may crash at its exit).
    /// </summary>
    public static async Task<string> RunAsync(ProcessStartSpec terminal, TimeSpan limit, string? after = null,
        params string[] lines)
    {
        var (ssh, arguments) = SshOf(terminal);
        var info = new ProcessStartInfo(ssh)
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            UseShellExecute = false, CreateNoWindow = true
        };
        foreach (var argument in WithServerTerminal(arguments)) info.ArgumentList.Add(argument);

        using var process = Process.Start(info) ?? throw new InvalidOperationException("ssh did not start");
        var output = new StringBuilder();
        var reading = Task.WhenAll(Copy(process.StandardOutput, output), Copy(process.StandardError, output));
        var watch = Stopwatch.StartNew();
        var typed = false;
        while (!process.HasExited && watch.Elapsed < limit)
        {
            await Task.Delay(500);
            string sofar;
            lock (output) sofar = output.ToString();
            string? text = null;
            if (!typed && (after is null || sofar.Contains(after, StringComparison.Ordinal)))
            {
                text = string.Concat(lines.Select(line => line + "\r"));
                typed = true;
            }
            else if (typed && watch.Elapsed > TimeSpan.FromSeconds(3))
            {
                text = "\r";
            }

            if (text is null || !await TypeAsync(process, text)) continue;
        }

        if (!process.HasExited) process.Kill(true);
        await reading.WaitAsync(TimeSpan.FromSeconds(10));
        lock (output) return output.ToString();
    }

    /// <summary>Types into the terminal; false once its input has closed (the command ended).</summary>
    private static async Task<bool> TypeAsync(Process process, string text)
    {
        try
        {
            await process.StandardInput.WriteAsync(text);
            await process.StandardInput.FlushAsync();
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static async Task Copy(StreamReader reader, StringBuilder into)
    {
        var buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer)) > 0)
            lock (into) into.Append(buffer, 0, read);
    }
}
