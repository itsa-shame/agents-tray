using AgentsToolkit.Sandbox.Services.Terminal;

namespace AgentsToolkit.Sandbox.Tests.Services.Terminal;

public class TerminalLaunchTests
{
    private static readonly string[] Arguments = ["run", "--account", "main"];

    [Fact]
    public void The_program_leads_its_own_process_group_as_in_a_real_terminal()
    {
        var (file, line) = TerminalLaunch.AsTerminalStarts("/opt/at/agents-toolkit-cli", Arguments, _ => true);

        if (OperatingSystem.IsLinux())
        {
            Assert.Equal("/usr/bin/setsid", file);
            Assert.Equal(["/opt/at/agents-toolkit-cli", .. Arguments], line);
        }
        else if (OperatingSystem.IsMacOS())
        {
            Assert.Equal("/usr/bin/perl", file);
            Assert.Equal("-e", line[0]);
            Assert.StartsWith("setpgrp(0, 0); exec", line[1], StringComparison.Ordinal);
            Assert.Equal(["/opt/at/agents-toolkit-cli", .. Arguments], line.Skip(2));
        }
        else
        {
            Assert.Equal(("/opt/at/agents-toolkit-cli", (IReadOnlyList<string>)Arguments), (file, line));
        }
    }

    [Fact]
    public void Without_the_tool_the_program_starts_as_it_is()
    {
        var (file, line) = TerminalLaunch.AsTerminalStarts("/opt/at/agents-toolkit-cli", Arguments, _ => false);

        Assert.Equal("/opt/at/agents-toolkit-cli", file);
        Assert.Equal(Arguments, line);
    }
}
