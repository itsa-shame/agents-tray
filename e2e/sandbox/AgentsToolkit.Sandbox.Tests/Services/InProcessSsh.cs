using System.Text;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Sandbox.Tests.Services;

/// <summary>
///     The tray's own command runner as its Core code calls it (HostKeyScanner, the setup steps' command lines), running the
///     ssh stand-in in this process instead of a program: so the product's real command lines drive the stand-in.
/// </summary>
public sealed class InProcessSsh(FakeServerFixture fixture) : ICommandRunner
{
    public CommandResult Run(ProcessStartSpec spec, string? input = null)
    {
        var result = fixture.SshAsync(spec.Arguments, input is null ? null : Encoding.UTF8.GetBytes(input)).GetAwaiter().GetResult();
        return new CommandResult(result.Code, result.Output, result.Errors);
    }
}
