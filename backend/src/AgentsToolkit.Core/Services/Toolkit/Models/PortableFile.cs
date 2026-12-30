namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>One file of a skill, by its path inside the skill's folder ('/' between the parts).</summary>
public sealed record PortableFile(string Path, byte[] Content);
