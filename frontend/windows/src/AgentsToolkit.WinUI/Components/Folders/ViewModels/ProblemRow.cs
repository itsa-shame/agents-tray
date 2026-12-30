namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>A mapping's problem in words with what to do, and the raw text behind it (Mutagen's or git's).</summary>
public sealed record ProblemRow(string Kind, string Text, string Detail)
{
    public bool HasDetail => Detail.Length > 0;

    public string Id => "folder-problem:" + Kind;
}
