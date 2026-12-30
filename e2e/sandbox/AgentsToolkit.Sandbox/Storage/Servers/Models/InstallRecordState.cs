namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>
///     A fake server's install record (<c>/var/lib/agents-toolkit-remote/install.json</c> on a real one): the tray install that
///     owns the server part, its build, its state (installing, installed, cleaned), the packages it added, whether it
///     created the service user and set linger.
/// </summary>
public sealed record InstallRecordState(string Owner)
{
    public string Build { get; init; } = "";

    public string State { get; init; } = "installing";

    public IReadOnlyList<string> PackagesAdded { get; init; } = [];

    public bool UserCreated { get; init; }

    public bool LingerSet { get; init; }

    public string UpdatedAt { get; init; } = "";
}
