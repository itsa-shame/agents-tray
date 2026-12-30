namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     What a folder mapping does about a working tree with CRLF line endings, asked once (docs/remote-agents/PLAN.md,
///     decision 19).
/// </summary>
public enum LineEndingChoice
{
    /// <summary>Nothing asked: the tree has LF endings, or the folder has no git, or the question has not come yet.</summary>
    None,

    /// <summary>The local repository was switched to LF (its own <c>core.autocrlf=false</c>, <c>core.eol=lf</c>).</summary>
    Lf,

    /// <summary>The tree keeps CRLF; the server's repository gets <c>core.autocrlf=true</c>.</summary>
    Crlf
}
