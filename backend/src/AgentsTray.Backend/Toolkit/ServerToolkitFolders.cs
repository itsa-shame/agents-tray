using AgentsTray.Backend.Machines;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Toolkit;

/// <summary>
///     The folders of the connected subscriptions of the servers whose link is up (docs/shared-toolkit/PLAN.md, U5, K5,
///     K13): a server takes part only while it follows this computer's toolkit, which it is asked once per link (the
///     first computer that asks is the one it follows). Each server says which of its subscriptions are connected and
///     there, and is told that a toolkit follows it, so its own copies leave the toolkit's kinds alone.
/// </summary>
/// <param name="installId">This tray install's id, the owner a server keeps.</param>
internal sealed class ServerToolkitFolders(MachineLinks links, Func<string> installId, ILogger<ServerToolkitFolders> logger)
{
    /// <summary>The servers that follow another computer's toolkit, by machine id: left out of every pass.</summary>
    public IReadOnlyCollection<string> Foreign
    {
        get
        {
            lock (_gate)
            {
                return _owners.Where(pair => pair.Value.Owner != installId()).Select(pair => pair.Key).ToList();
            }
        }
    }

    /// <summary>A server's link came up or went.</summary>
    public event EventHandler? LinksChanged
    {
        add => links.StateChanged += value;
        remove => links.StateChanged -= value;
    }

    /// <summary>How long a server's short answer (its folders, its owner) may take.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, (object Link, string Owner)> _owners = new(StringComparer.Ordinal);

    /// <summary>
    ///     The servers' connected folders, and <paramref name="joining" />'s (machine and subscription) when it is to
    ///     join; a server that does not answer is left out of this pass.
    /// </summary>
    public IReadOnlyList<RemoteToolkitFolder> Connected((string Machine, string Account)? joining = null)
    {
        var folders = new List<RemoteToolkitFolder>();
        foreach (var server in Linked())
            try
            {
                if (!Follows(server)) continue;

                server.AskAsync((machine, cancel) => machine.Toolkit.SetEnabledAsync(true, cancel), Limit)
                    .GetAwaiter().GetResult();
                var ids = server.AskAsync((machine, cancel) => machine.Toolkit.FoldersAsync(cancel), Limit)
                    .GetAwaiter().GetResult().ToList();
                if (joining is var (machine, account) && machine == server.MachineId && !ids.Contains(account))
                    ids.Add(account);
                folders.AddRange(ids.Select(id => new RemoteToolkitFolder(server, id)));
            }
            catch (BackendException error)
            {
                logger.LogWarning("toolkit: the server {Server} was left out of the pass: {Error}", server.MachineId,
                    error.Message);
            }

        return folders;
    }

    /// <summary>The toolkit was disabled: every linked server that followed it is told so.</summary>
    public void Disable()
    {
        foreach (var server in Linked())
            try
            {
                if (Follows(server))
                    server.AskAsync((machine, cancel) => machine.Toolkit.SetEnabledAsync(false, cancel), Limit)
                        .GetAwaiter().GetResult();
            }
            catch (BackendException error)
            {
                logger.LogWarning("toolkit: the server {Server} could not be told: {Error}", server.MachineId,
                    error.Message);
            }
    }

    /// <summary>Whether any server's link is up.</summary>
    public bool Any()
    {
        return links.All.Any(connection => connection.Link is not null);
    }

    private IEnumerable<ServerMachineHost> Linked()
    {
        return links.All.Where(connection => connection.Link is not null)
            .Select(connection => new ServerMachineHost(connection.Link!))
            .ToList();
    }

    /// <summary>Asked once per link: the owner a server keeps does not change while the link lasts.</summary>
    private bool Follows(ServerMachineHost server)
    {
        lock (_gate)
        {
            if (_owners.TryGetValue(server.MachineId, out var known) && ReferenceEquals(known.Link, server.Link))
                return known.Owner == installId();
        }

        var owner = server.AskAsync((machine, cancel) => machine.Toolkit.ClaimAsync(installId(), cancel), Limit)
            .GetAwaiter().GetResult();
        lock (_gate)
        {
            _owners[server.MachineId] = (server.Link, owner);
        }

        if (owner != installId())
            logger.LogWarning("toolkit: the server {Server} follows another computer's toolkit", server.MachineId);
        return owner == installId();
    }
}
