namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>A folder mapping's key: a local folder has at most one copy on each machine.</summary>
public sealed record FolderMappingKey(string MachineId, string LocalFolder);
