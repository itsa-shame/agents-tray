using AgentsToolkit.Core.Platform;
using AgentsToolkit.Sandbox.Logging;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Tests.Logging;

public sealed class EmulatorLoggingTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-emu-logs-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void Information_goes_to_stdout_warnings_and_errors_to_stderr_debug_to_neither()
    {
        using var terminal = new TerminalCapture();
        var logger = terminal.Logger<EmulatorLoggingTests>();

        logger.LogDebug("emulator trace");
        logger.LogInformation("2.1.0 (Claude Code)");
        logger.LogWarning("careful");
        logger.LogError("Cancelled.");

        Assert.Equal("2.1.0 (Claude Code)\n", terminal.Output);
        Assert.Equal("careful\nCancelled.\n", terminal.Errors);
    }

    [Fact]
    public void Values_are_printed_as_plain_text_and_an_empty_line_stays_a_line()
    {
        using var terminal = new TerminalCapture();
        var logger = terminal.Logger<EmulatorLoggingTests>();

        logger.LogInformation("Found {Name} [{Id}] Version {Version}", "Claude Code", "Anthropic.ClaudeCode", "2.1.0");
        logger.LogInformation("");
        logger.LogInformation("tab 1 of window id {Id} on {Os}", 12345, DayOfWeek.Monday);

        Assert.Equal("Found Claude Code [Anthropic.ClaudeCode] Version 2.1.0\n\ntab 1 of window id 12345 on Monday\n",
            terminal.Output);
    }

    [Fact]
    public void A_prompt_keeps_the_cursor_on_its_line()
    {
        using var terminal = new TerminalCapture();
        var logger = terminal.Logger<EmulatorLoggingTests>();

        logger.LogPrompt("Paste code here if prompted > ");
        logger.LogInformation("Login successful.");

        Assert.Equal("Paste code here if prompted > Login successful.\n", terminal.Output);
    }

    [Fact]
    public void The_file_keeps_the_trace_and_the_output()
    {
        using (var terminal = new TerminalCapture(_folder.FullName))
        {
            var logger = terminal.Logger<EmulatorLoggingTests>();
            logger.LogDebug("Registered with the hub as {Id}", "a1");
            logger.LogInformation("Login successful.");
            logger.LogError("Cancelled.");
        }

        var file = Assert.Single(_folder.GetFiles("emulator-test-*.log"));
        var lines = File.ReadAllLines(file.FullName);
        Assert.Contains(lines, line => line.Contains(" DBG ") && line.EndsWith("Registered with the hub as a1"));
        Assert.Contains(lines, line => line.Contains(" INF ") && line.EndsWith("Login successful."));
        Assert.Contains(lines, line => line.Contains(" ERR ") && line.EndsWith("Cancelled."));
    }

    [Fact]
    public void Outside_a_sandbox_there_is_no_log_folder()
    {
        var saved = Environment.GetEnvironmentVariable(Machine.SandboxVariable);
        try
        {
            Environment.SetEnvironmentVariable(Machine.SandboxVariable, null);
            Assert.Null(EmulatorLogging.LogFolder());

            var sandboxFile = Path.Combine(_folder.FullName, "sandbox.json");
            Environment.SetEnvironmentVariable(Machine.SandboxVariable, sandboxFile);
            Assert.Equal(Path.Combine(_folder.FullName, EmulatorLogging.LogFolderName), EmulatorLogging.LogFolder());
        }
        finally
        {
            Environment.SetEnvironmentVariable(Machine.SandboxVariable, saved);
        }
    }
}
