namespace AgentsToolkit.Core.Services.Installations.Models;

/// <summary>
///     An agent's own installer as its documentation gives it: a PowerShell script run with <c>irm &lt;url&gt; | iex</c>
///     on Windows, else a shell script run with <c>curl -fsSL &lt;url&gt; | &lt;runner&gt;</c>.
/// </summary>
/// <param name="Runner">The shell the script asks for: bash, or sh.</param>
public sealed record InstallerScripts(string PowerShell, string Shell, string Runner);