using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.WinUI.Components.Subscriptions.Models;

/// <summary>
///     What the Add subscription window knows of the machines, as the shell last had it: the machines
///     (<c>machines.list</c> / <c>machines.changed</c>, this computer first) and the last scan (agents installed and
///     signed in, here and on each connected server).
/// </summary>
public sealed record MachineFacts(IReadOnlyList<Machine> Machines, SessionsSnapshot? Scan)
{
    public static readonly MachineFacts None = new([], null);
}
