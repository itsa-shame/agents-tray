using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Toolkit;

/// <summary>
///     The folders of the connected subscriptions of the servers whose link is up (docs/shared-toolkit/PLAN.md, U5, K5,
///     K13): a server takes part only while it follows this computer's toolkit, which it is asked once per link (the
///     first computer that asks is the one it follows). Each server says which of its subscriptions are connected and
///     there, and is told that a toolkit follows it, so its own copies leave the toolkit's kinds alone.
/// </summary>
/// <param name="installId">This tray install's id, the owner a server keeps.</param>
/// <param name="access">Whether the user has let a server have the toolkit; without that it takes no part, as if not linked.</param>
internal sealed class ServerToolkitFolders(MachineLinks links, Func<string> installId, ServerAccess access,
    ILogger<ServerToolkitFolders> logger)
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

    /// <summary>A server's link came up or went, or what a server may have changed.</summary>
    public event EventHandler? LinksChanged
    {
        add
        {
            links.StateChanged += value;
            access.Changed += value;
        }
        remove
        {
            links.StateChanged -= value;
            access.Changed -= value;
        }
    }

    /// <summary>How long a server's short answer (its folders, its owner) may take.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, (object Link, string Owner)> _owners = new(StringComparer.Ordinal);

    /// <summary>
    ///     The servers' connected folders, and <paramref name="joining" />'s (machine and subscription) when it is to
    ///     join; a server that does not answer is left out of this pass.
    /// </summary>
    /// <param name="claim">
    ///     A pass of the enabled toolkit: a server that follows no computer's toolkit becomes this one's and is told so.
    ///     False for a look before the toolkit is enabled (a preview, the first merge until it is done): nothing is
    ///     written on the servers, and one that follows another computer is left out.
    /// </param>
    public IReadOnlyList<RemoteToolkitFolder> Connected((string Machine, string Account)? joining = null,
        bool claim = true)
    {
        var folders = new List<RemoteToolkitFolder>();
        foreach (var server in Linked())
            try
            {
                // One that may have nothing takes part only to give back what it was given before.
                var takesPart = !Allows(server.MachineId) ? IsOurs(server) : claim ? Claim(server) : IsFree(server);
                if (!takesPart) continue;

                var ids = server.AskAsync((machine, cancel) => machine.Toolkit.FoldersAsync(cancel), Limit)
                    .GetAwaiter().GetResult().ToList();
                if (joining is var (machine, account) && machine == server.MachineId && !ids.Contains(account))
                    ids.Add(account);
                folders.AddRange(ids.Select(id => new RemoteToolkitFolder(server, id, key => MayHave(server.MachineId, key))));
            }
            catch (BackendException error)
            {
                logger.LogWarning("toolkit: the server {Server} was left out of the pass: {Error}", server.MachineId,
                    error.Message);
            }

        return folders;
    }

    /// <summary>The first merge is done: each linked server that follows no other computer's toolkit becomes this one's.</summary>
    public void ClaimAll()
    {
        foreach (var server in Linked().Where(server => Allows(server.MachineId)))
            try
            {
                Claim(server);
            }
            catch (BackendException error)
            {
                logger.LogWarning("toolkit: the server {Server} could not be claimed: {Error}", server.MachineId,
                    error.Message);
            }
    }

    /// <summary>
    ///     The toolkit was disabled: every linked server that followed it is told so, which lets it go (the next
    ///     computer to link it claims it, this one again included).
    /// </summary>
    public void Disable()
    {
        foreach (var server in Linked())
            try
            {
                if (!Follows(server)) continue;

                server.AskAsync((machine, cancel) => machine.Toolkit.SetEnabledAsync(false, cancel), Limit)
                    .GetAwaiter().GetResult();
                lock (_gate)
                {
                    _owners.Remove(server.MachineId);
                }
            }
            catch (BackendException error)
            {
                logger.LogWarning("toolkit: the server {Server} could not be told: {Error}", server.MachineId,
                    error.Message);
            }
    }

    /// <summary>Whether any server takes part now.</summary>
    public bool Any()
    {
        return Linked().Any();
    }

    private bool MayHave(string machineId, ToolkitKey key)
    {
        var given = access.Of(machineId);
        return key.Kind == ToolkitKind.Servers ? given.Servers.Contains(key.Name, StringComparer.Ordinal) : given.Guides;
    }

    /// <summary>Whether the user has let the server have any of the toolkit.</summary>
    public bool Allows(string machineId)
    {
        return access.Of(machineId).Toolkit;
    }

    private IEnumerable<ServerMachineHost> Linked()
    {
        return links.All.Where(connection => connection.Link is not null)
            .Select(connection => new ServerMachineHost(connection.Link!))
            .ToList();
    }

    /// <summary>The server follows this computer's toolkit, claimed now if it followed none, and is told that one follows it.</summary>
    private bool Claim(ServerMachineHost server)
    {
        if (!Follows(server)) return false;

        server.AskAsync((machine, cancel) => machine.Toolkit.SetEnabledAsync(true, cancel), Limit)
            .GetAwaiter().GetResult();
        return true;
    }

    /// <summary>The server follows no computer's toolkit, or this one's: asked, nothing written there.</summary>
    private bool IsFree(ServerMachineHost server)
    {
        var owner = server.AskAsync((machine, cancel) => machine.Toolkit.OwnerAsync(cancel), Limit)
            .GetAwaiter().GetResult();
        return owner is null || owner == installId();
    }

    /// <summary>The server follows this computer's toolkit already; nothing written there.</summary>
    private bool IsOurs(ServerMachineHost server)
    {
        return server.AskAsync((machine, cancel) => machine.Toolkit.OwnerAsync(cancel), Limit)
            .GetAwaiter().GetResult() == installId();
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
