using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Ssh;

/// <summary>
///     How OpenSSH asks for a password without a terminal: the program <c>SSH_ASKPASS</c> names, run with the prompt as
///     its argument, its stdout the answer — only when <c>SSH_ASKPASS_REQUIRE</c> says to use it (the tray sets
///     <c>force</c> and names its CLI, which asks the backend). The answer is never logged.
/// </summary>
public static class SshAskpass
{
    private const string Variable = "SSH_ASKPASS";
    private const string RequireVariable = "SSH_ASKPASS_REQUIRE";
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>The helper's answer; null when there is none or it failed (ssh then stops asking).</summary>
    public static string? Ask(string prompt, ILogger logger)
    {
        var program = Environment.GetEnvironmentVariable(Variable);
        if (string.IsNullOrEmpty(program) || Environment.GetEnvironmentVariable(RequireVariable) is not ("force" or "prefer"))
            return null;

        var info = new ProcessStartInfo(program)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardInput = true
        };
        info.ArgumentList.Add(prompt);
        try
        {
            using var process = Process.Start(info);
            if (process is null) return null;

            process.StandardInput.Close();
            var answer = process.StandardOutput.ReadToEndAsync();
            if (!process.WaitForExit(Limit))
            {
                process.Kill(true);
                return null;
            }

            logger.LogDebug("ssh: askpass {Program} ended {Code}", program, process.ExitCode);
            return process.ExitCode == 0 ? answer.Result.TrimEnd('\r', '\n') : null;
        }
        catch (Win32Exception error)
        {
            logger.LogDebug(error, "ssh: askpass {Program} did not start", program);
            return null;
        }
    }
}
