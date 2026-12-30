using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Processes;

/// <summary>Runs a helper command to completion. Secrets go through stdin, never the command line.</summary>
public interface ICommandRunner
{
    CommandResult Run(ProcessStartSpec spec, string? input = null);
}