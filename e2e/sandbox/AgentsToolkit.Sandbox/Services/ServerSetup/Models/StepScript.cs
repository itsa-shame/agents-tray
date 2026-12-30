namespace AgentsToolkit.Sandbox.Services.ServerSetup.Models;

/// <summary>
///     A script the tray sent through the setup wrapper, as the fake server reads it: which step it is, its preamble's
///     parameters (<c>owner</c>, <c>key</c>, <c>job_token</c>, <c>command</c>, <c>url</c>, <c>runner</c>), and for the root
///     helper run through a setup login the words its <c>set --</c> line gives it (<c>update &lt;token&gt;</c>,
///     <c>clean &lt;token&gt; …</c>).
/// </summary>
public sealed record StepScript(StepKind Kind, IReadOnlyDictionary<string, string> Parameters, IReadOnlyList<string> HelperWords)
{
    public string? Parameter(string name)
    {
        return Parameters.TryGetValue(name, out var value) ? value : null;
    }
}
