namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>Where a page is in the store.</summary>
public sealed record StorePath(string Workspace, string Project, string Path);
