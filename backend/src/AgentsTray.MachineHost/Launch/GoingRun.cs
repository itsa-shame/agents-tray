using AgentsTray.Domain.Launch;

namespace AgentsTray.MachineHost.Launch;

/// <summary>A headless run that goes on, with its agent's process.</summary>
public sealed record GoingRun(HeadlessRun Run, int Pid, string Prompt);
