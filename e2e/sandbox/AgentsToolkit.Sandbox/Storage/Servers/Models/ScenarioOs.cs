namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>What the probe prints about the server.</summary>
public sealed record ScenarioOs
{
    public string Id { get; init; } = "ubuntu";
    public string Version { get; init; } = "24.04";
    public string Name { get; init; } = "Ubuntu 24.04 LTS";
    public string Machine { get; init; } = "x86_64";
    public string Glibc { get; init; } = "2.39";
    public long FreeKb { get; init; } = 40_000_000;
    public bool Systemd { get; init; }
}
