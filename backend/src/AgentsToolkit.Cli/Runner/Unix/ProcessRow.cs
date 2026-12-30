namespace AgentsToolkit.Cli.Runner.Unix;

/// <summary>One process of <see cref="ProcessTable" />: its id, its parent's, its process group's and its command name.</summary>
internal sealed record ProcessRow(int Pid, int Parent, int Group, string Command = "");
