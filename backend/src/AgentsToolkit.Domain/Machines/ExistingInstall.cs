namespace AgentsToolkit.Domain.Machines;

/// <summary>A server part the probe found on a server, by its install record (the data of the decision-20 dialog).</summary>
/// <param name="Kind">What it is to this tray.</param>
public sealed record ExistingInstall(ExistingInstallKind Kind)
{
    /// <summary>The build it records (<c>&lt;Version&gt;+&lt;commit&gt;</c>); null when none is recorded or it does not read.</summary>
    public string? Build { get; init; }

    /// <summary>Whether its setup created the service user (a full clean removes it then).</summary>
    public bool UserCreated { get; init; }

    /// <summary>The packages its setup added, dependencies included (a clean removes them).</summary>
    public IReadOnlyList<string> PackagesAdded { get; init; } = [];
}
