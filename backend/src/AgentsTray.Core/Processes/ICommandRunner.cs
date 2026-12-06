using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Processes;

/// <summary>Runs a helper command to completion. Secrets go through stdin, never the command line.</summary>
public interface ICommandRunner
{
    CommandResult Run(ProcessStartSpec spec, string? input = null);
}