namespace AgentsToolkit.WinUI.TestEngine.Services.Diagnostics.Models;

/// <summary>What a <see cref="TreeDump" /> keeps.</summary>
/// <param name="IncludeHidden">Controls with IsVisible false, and their children.</param>
/// <param name="OnlyIdentified">Only the branches that lead to a control with an AutomationId.</param>
public sealed record TreeDumpOptions(bool IncludeHidden, bool OnlyIdentified, int MaxDepth)
{
    public static TreeDumpOptions Full { get; } = new(true, false, 64);

    public static TreeDumpOptions Shown { get; } = new(false, false, 64);

    public static TreeDumpOptions IdsOnly { get; } = new(false, true, 64);
}
