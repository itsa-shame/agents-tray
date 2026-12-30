namespace AgentsToolkit.WinUI.Components.Machines.Models;

/// <summary>What the existing-install choice offers besides Clean first (decision 20).</summary>
public enum ExistingAction
{
    /// <summary>This install's part of an older build: a setup through the session updates it in place.</summary>
    UpdateInPlace,

    /// <summary>This install's part of this build, or one left half-way: a setup through the session repairs it.</summary>
    SetUpAgain,

    /// <summary>Another install's, a broken one, or a newer build: only a clean helps.</summary>
    CleanOnly
}
