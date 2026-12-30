using System.Diagnostics;
using AgentsToolkit.Sandbox.Helpers;

namespace AgentsToolkit.Sandbox.Tests.Helpers;

public class ShellChildrenTests
{
    [Fact]
    public async Task A_long_shell_command_runs_a_shell_and_a_program_until_it_is_ended()
    {
        var (shell, program) = await ShellChildren.StartAsync(60);
        try
        {
            Assert.NotEqual(shell, program);
            Assert.False(Process.GetProcessById(shell).HasExited);
            Assert.False(Process.GetProcessById(program).HasExited);
            Assert.Equal(OperatingSystem.IsWindows() ? "PING" : "sleep",
                Process.GetProcessById(program).ProcessName, StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            foreach (var pid in new[] { program, shell })
                try
                {
                    Process.GetProcessById(pid).Kill();
                }
                catch (ArgumentException)
                {
                    // Already gone.
                }
        }
    }
}
