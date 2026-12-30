namespace AgentsToolkit.Core.Services.ServerSetup.Archives;

/// <summary>A server part's archive on this computer.</summary>
/// <param name="File">Its full path.</param>
/// <param name="Folder">The folder inside it (<c>agents-toolkit-server-&lt;version&gt;-linux-&lt;arch&gt;</c>).</param>
/// <param name="Size">Its size in bytes.</param>
public sealed record ServerArchive(string File, string Folder, long Size);
