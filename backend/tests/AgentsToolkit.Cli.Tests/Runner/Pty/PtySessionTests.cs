using System.Diagnostics;
using System.Runtime.Versioning;
using AgentsToolkit.Cli.Commands;
using AgentsToolkit.Cli.Runner.Typing;
using AgentsToolkit.Cli.Runner.Unix.Pty;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Tests.Runner.Pty;

/// <summary>A program on a real pseudo terminal, started through the built CLI as <c>run</c> does (macOS, Linux).</summary>
[UnsupportedOSPlatform("windows")]
public sealed class PtySessionTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task A_prompt_is_typed_into_a_program_that_reads_single_keys()
    {
        if (OperatingSystem.IsWindows()) return;

        using var pty = PtySession.Open();
        using var program = Start(pty, "stty raw -echo; printf 'ready\\r\\n'; cat -v");
        await UntilAsync(() => pty.Screen().Contains("ready", StringComparison.Ordinal) && pty.ReadsKeys);

        Assert.Equal(RunnerTyping.Typed, new PromptTyping(pty).Type("Fix the login page and its tests\nthen stop", false, false).Outcome);
        const string paste = "^[[200~Fix the login page and its tests^Mthen stop^[[201~";
        Assert.Contains(paste, pty.Screen(), StringComparison.Ordinal);
        Assert.DoesNotContain(paste + "^M", pty.Screen(), StringComparison.Ordinal);

        pty.PressEnter();
        await UntilAsync(() => pty.Screen().Contains(paste + "^M", StringComparison.Ordinal));
        program.Kill(true);
    }

    [Fact]
    public async Task The_terminal_is_the_program_s_own_and_its_exit_code_comes_back()
    {
        if (OperatingSystem.IsWindows()) return;

        using var pty = PtySession.Open();
        using var program = Start(pty, "tty; stty size; test -t 0 -a -t 1 -a -t 2 && echo all; : < /dev/tty && echo own; exit 7");
        await program.WaitForExitAsync().WaitAsync(Wait);
        await pty.DrainAsync();

        var screen = pty.Screen();
        Assert.Contains(pty.Terminal, screen, StringComparison.Ordinal);
        Assert.Contains("all\nown", screen, StringComparison.Ordinal);
        Assert.Equal(7, program.ExitCode);
    }

    [Fact]
    public async Task A_program_that_is_not_there_ends_with_a_failure()
    {
        if (OperatingSystem.IsWindows()) return;

        using var pty = PtySession.Open();
        using var program = Start(pty, ["/nowhere/agent"]);
        await program.WaitForExitAsync().WaitAsync(Wait);

        Assert.NotEqual(0, program.ExitCode);
    }

    private static Process Start(PtySession pty, string script)
    {
        return Start(pty, ["/bin/sh", "-c", script]);
    }

    private static Process Start(PtySession pty, string[] program)
    {
        var spec = PtyChildCommand.Wrap(new ProcessStartSpec(program[0], program[1..], ProcessStartSpec.NoEnvironment, "/"),
            pty.Terminal, Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet");
        var info = new ProcessStartInfo(spec.FileName)
            { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in spec.Arguments) info.ArgumentList.Add(argument);
        return Process.Start(info)!;
    }

    private static async Task UntilAsync(Func<bool> done)
    {
        var watch = Stopwatch.StartNew();
        while (!done() && watch.Elapsed < Wait) await Task.Delay(50);
        Assert.True(done());
    }
}
