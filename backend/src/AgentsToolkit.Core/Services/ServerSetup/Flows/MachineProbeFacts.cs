using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>A look at a server: the probe as read, and the output it was read from (the facts not carried on the wire).</summary>
public sealed record MachineProbeFacts(MachineProbe Probe, StepOutput Output);
