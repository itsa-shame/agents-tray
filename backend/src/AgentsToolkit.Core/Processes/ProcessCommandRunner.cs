using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Processes;

public sealed class ProcessCommandRunner(TimeSpan? timeout = null) : ICommandRunner
{
    /// <summary>UTF-8 without a byte order mark, which a program would read as part of its input.</summary>
    private static readonly UTF8Encoding Utf8 = new(false);

    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(10);

    public CommandResult Run(ProcessStartSpec spec, string? input = null)
    {
        var info = new ProcessStartInfo(Machine.Current.Program(spec.FileName))
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            // Without it Windows encodes the input in the console's code page: every character outside it is lost,
            // and the program reads bytes that are no UTF-8.
            StandardInputEncoding = Utf8,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = spec.WorkingDirectory ?? ""
        };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);

        ProcessEnvironment.Apply(info, spec.Environment);
        try
        {
            using var process = Process.Start(info);
            if (process is null) return CommandResult.NotStarted($"{spec.FileName} did not start");

            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            if (input is not null) process.StandardInput.Write(input);

            process.StandardInput.Close();
            if (!process.WaitForExit(_timeout))
            {
                process.Kill(true);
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