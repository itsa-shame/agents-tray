using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.Processes;
using ShimFolder = AgentsToolkit.Core.Services.FolderSync.Mutagen.SshShim;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Shim;

/// <summary>
///     The CLI as Mutagen's and git's <c>ssh</c> and <c>scp</c> on Windows (docs/remote-agents/measurements/s4-s5-folders.md):
///     run from the CLI's <c>mutagen-ssh</c> folder under those names. ssh: the system's ssh with the tray's configuration
///     (<c>-F</c>, never asking), the caller's stdin and stdout handed to it as they are (the agent's channel), its stderr
///     read for a marker the remote command prints last with its exit code, which becomes this process's: Windows' ssh
///     may crash at its exit and lose it, and Mutagen decides on that code whether to install its agent. scp: the file
///     sent through <c>ssh … cat</c> with its size checked, the code reported the same way.
/// </summary>
internal sealed partial class WindowsSshShim(ShimMode mode, string ssh, string config, ILogger logger)
{
    /// <summary>The exit code of a connection that failed (ssh's own); also used when ssh's code is lost.</summary>
    private const int Lost = 255;

    private const string Marker = "agents-toolkit-exit:";

    /// <summary>Options of ssh and scp that take a value in the next argument.</summary>
    private static readonly HashSet<string> WithValue = ["-o", "-l", "-i", "-J", "-E", "-F", "-c", "-m", "-b", "-D", "-L", "-R", "-S", "-W", "-w", "-Q", "-O", "-B"];

    /// <summary>The shim's mode when this process was started as one: the CLI's <c>mutagen-ssh\ssh.exe</c> or <c>scp.exe</c>.</summary>
    public static ShimMode? ModeOf(string? processPath)
    {
        if (processPath is null) return null;

        var folder = Path.GetFileName(Path.GetDirectoryName(processPath));
        if (!string.Equals(folder, ShimFolder.WindowsFolder, StringComparison.OrdinalIgnoreCase)) return null;

        return Path.GetFileNameWithoutExtension(processPath).ToLowerInvariant() switch
        {
            "ssh" => ShimMode.Ssh,
            "scp" => ShimMode.Scp,
            _ => null
        };
    }

    public int Run(IReadOnlyList<string> args)
    {
        var parsed = ShimArguments.Parse(args, WithValue);
        if (parsed is null)
        {
            Error("agents-toolkit-cli (ssh shim): no host in the arguments");
            return Lost;
        }

        return mode == ShimMode.Ssh ? RunSsh(parsed) : RunScp(parsed);
    }

    private int RunSsh(ShimArguments parsed)
    {
        var command = string.Join(' ', parsed.Rest);
        string[] arguments =
        [
            "-F", config, "-o", "BatchMode=yes", .. parsed.Options, .. parsed.Port is { } port ? ["-p", port] : Array.Empty<string>(),
            parsed.Host, "--", command.Length == 0 ? command : Reporting(command)
        ];
        return Start(arguments, null);
    }

    private int RunScp(ShimArguments parsed)
    {
        if (parsed.Rest.Count < 1)
        {
            Error("agents-toolkit-cli (scp shim): expected <file> <host>:<name>");
            return Lost;
        }

        // scp's arguments: <source> <host>:<name>; ShimArguments took the source for the host.
        var source = parsed.Host;
        var destination = parsed.Rest[^1];
        var colon = destination.IndexOf(':');
        if (colon <= 0)
        {
            Error("agents-toolkit-cli (scp shim): the destination is not <host>:<name>");
            return Lost;
        }

        var bytes = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, source));
        var name = ShellQuote.Posix(destination[(colon + 1)..]);
        var copy = $"cat > {name} && [ \"$(wc -c < {name})\" -eq {bytes.Length} ]";
        string[] arguments =
        [
            "-F", config, "-T", "-o", "BatchMode=yes",
            .. parsed.Options.Where(option => option != "-C"),
            .. parsed.Port is { } port ? ["-p", port] : Array.Empty<string>(),
            destination[..colon], "--", Reporting(copy)
        ];
        return Start(arguments, bytes);
    }

    /// <summary>The command, then its exit code printed on stderr as the last line.</summary>
    private static string Reporting(string command)
    {
        return command + "; printf '\\n" + Marker + "%d\\n' \"$?\" >&2";
    }

    /// <summary>ssh with the caller's stdin and stdout (or the file on its stdin), its stderr filtered; the code reported.</summary>
    private int Start(string[] arguments, byte[]? input)
    {
        var info = new ProcessStartInfo(ssh)
        {
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardInput = input is not null
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);

        using var process = Process.Start(info) ?? throw new InvalidOperationException($"{ssh} did not start");
        using var job = OperatingSystem.IsWindows() ? InJob(process) : null;
        int? reported = null;
        var errors = Task.Run(() => reported = Filter(process.StandardError));
        if (input is not null)
        {
            process.StandardInput.BaseStream.Write(input);
            process.StandardInput.Close();
        }

        process.WaitForExit();
        errors.Wait();
        var code = reported ?? (process.ExitCode is >= 0 and <= 255 ? process.ExitCode : Lost);
        logger.LogDebug("ssh shim: {Mode} to {Host} ended {Code} (ssh {Raw})", mode, arguments[^3], code, process.ExitCode);
        return code;
    }

    /// <summary>
    ///     ssh's stderr passed on but the marker, whose code is returned. The marker is printed after a line break of its
    ///     own, so the line before it is held back one line: when it is that break's empty line it is dropped.
    /// </summary>
    private static int? Filter(StreamReader stderr)
    {
        int? reported = null;
        string? held = null;
        using var output = Console.OpenStandardError();
        while (stderr.ReadLine() is { } line)
        {
            var match = MarkerLine().Match(line);
            if (match.Success)
            {
                reported = int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (held is { Length: > 0 }) Write(output, held);
                held = null;
                continue;
            }

            if (held is not null) Write(output, held);
            held = line;
        }

        if (held is not null) Write(output, held);
        return reported;
    }

    private static void Write(Stream output, string line)
    {
        output.Write(Encoding.UTF8.GetBytes(line + "\n"));
        output.Flush();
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
        catch (System.ComponentModel.Win32Exception error)
        {
            logger.LogDebug(error, "ssh shim: ssh is not in a job");
            return null;
        }
    }

    private static void Error(string message)
    {
        using var output = Console.OpenStandardError();
        Write(output, message);
    }

    [GeneratedRegex(@"\A" + Marker + @"(\d{1,3})\s*\z")]
    private static partial Regex MarkerLine();
}
