namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     How an <c>ssh</c> the tray starts reaches a server: <c>ssh -F &lt;ConfigFile&gt; &lt;Host&gt;</c>, where
///     <see cref="Host" /> is the server's entry in the tray's SSH configuration (address, port, user, identity file,
///     known hosts, keep-alive), so the relay, the terminals and Mutagen share one description of it.
/// </summary>
/// <param name="ConfigFile">The tray's SSH configuration (<c>&lt;data&gt;/ssh/config</c>).</param>
/// <param name="Host">The server's <c>Host</c> name in it: <c>agents-toolkit-&lt;machine id&gt;</c>.</param>
public sealed record SshTarget(string ConfigFile, string Host);
