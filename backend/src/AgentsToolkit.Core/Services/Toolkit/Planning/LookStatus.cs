namespace AgentsToolkit.Core.Services.Toolkit.Planning;

/// <summary>What happened to an entry in a folder since the toolkit's last pass there.</summary>
public enum LookStatus
{
    /// <summary>Not there, as before (or never asked to be).</summary>
    Absent,

    /// <summary>There, as the toolkit left it.</summary>
    Same,

    /// <summary>There and changed, or there for the first time.</summary>
    Edit,

    /// <summary>Was there, is gone.</summary>
    Removed
}
