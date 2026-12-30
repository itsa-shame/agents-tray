using System.Diagnostics;
using System.Text;
using AgentsToolkit.Core.Services.Launch.Commands;

namespace AgentsToolkit.Cli.Tests;

/// <summary>
///     The built CLI started as a process on a scratch home, its standard streams redirected (so it never has a terminal):
///     what a script or the tray's terminal sees of it.
/// </summary>
internal sealed class BuiltCli(TempDir home)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>The command run to its end, with <paramref name="input" /> on its stdin (then closed).</summary>
    public async Task<CliResult> RunAsync(string? input, IReadOnlyDictionary<string, string>? environment,
        params string[] args)
    {
        using var process = Start(environment, args);
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (input is not null) await process.StandardInput.WriteAsync(input);
        process.StandardInput.Close();

        using var timeout = new CancellationTokenSource(Timeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            throw new TimeoutException($"agents-toolkit-cli {string.Join(' ', args)} did not end within {Timeout}.");
        }

        return new CliResult(process.ExitCode, await output, await error);
    }

    /// <summary>The built CLI started on the scratch home, its standard streams redirected.</summary>
    public Process Start(IReadOnlyDictionary<string, string>? environment, params string[] args)
    {
        var info = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false)
        };
        info.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "agents-toolkit-cli.dll"));
        foreach (var argument in args) info.ArgumentList.Add(argument);

        info.Environment["USERPROFILE"] = home.Path;
        info.Environment["HOME"] = home.Path;
        info.Environment["XDG_DATA_HOME"] = home.Combine("share");
        // A session started by the tray carries its subscription; the test's records belong to none.
        info.Environment.Remove(ClaudeCommand.AccountVariable);
        info.Environment.Remove("AGENTS_TOOLKIT_ASKPASS");
        foreach (var (name, value) in environment ?? new Dictionary<string, string>()) info.Environment[name] = value;

        return Process.Start(info) ?? throw new InvalidOperationException("The CLI did not start.");
    }
}
