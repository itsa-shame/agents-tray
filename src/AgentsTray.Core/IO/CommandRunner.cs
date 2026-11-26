using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AgentsTray.Core.Launch;

namespace AgentsTray.Core.IO;

/// <summary>What a short helper command (security, secret-tool, ps, osascript, hyprctl) printed.</summary>
public sealed record CommandResult(int ExitCode, string Output, string Error)
{
    public bool Succeeded => ExitCode == 0;

    public static CommandResult NotStarted(string error) => new(-1, "", error);
}

/// <summary>Runs a helper command to completion. Secrets go through stdin, never the command line.</summary>
public interface ICommandRunner
{
    CommandResult Run(ProcessStartSpec spec, string? input = null);
}

public sealed class ProcessCommandRunner(TimeSpan? timeout = null) : ICommandRunner
{
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(10);

    public CommandResult Run(ProcessStartSpec spec, string? input = null)
    {
        var info = new ProcessStartInfo(spec.FileName)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = spec.WorkingDirectory ?? "",
        };
        foreach (var argument in spec.Arguments)
        {
            info.ArgumentList.Add(argument);
        }

        ProcessEnvironment.Apply(info, spec.Environment);
        try
        {
            using var process = Process.Start(info);
            if (process is null)
            {
                return CommandResult.NotStarted($"{spec.FileName} did not start");
            }

            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (input is not null)
            {
                process.StandardInput.Write(input);
            }

            process.StandardInput.Close();
            if (!process.WaitForExit(_timeout))
            {
                process.Kill(entireProcessTree: true);
                return CommandResult.NotStarted($"{spec.FileName} did not finish in {_timeout.TotalSeconds:0} s");
            }

            return new CommandResult(process.ExitCode, output.GetAwaiter().GetResult(), error.GetAwaiter().GetResult());
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException
            or PlatformNotSupportedException)
        {
            return CommandResult.NotStarted(exception.Message);
        }
    }
}

public static class ProcessEnvironment
{
    /// <summary>Applies a spec's environment: a null value removes the variable.</summary>
    public static void Apply(ProcessStartInfo info, IReadOnlyDictionary<string, string?> environment)
    {
        foreach (var (name, value) in environment)
        {
            if (value is null)
            {
                info.Environment.Remove(name);
            }
            else
            {
                info.Environment[name] = value;
            }
        }
    }

    public static void Remove(ProcessStartInfo info, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            info.Environment.Remove(name);
        }
    }
}
