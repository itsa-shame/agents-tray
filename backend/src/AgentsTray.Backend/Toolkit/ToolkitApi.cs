using AgentsTray.Backend.Machines;
using AgentsTray.Domain.Toolkit;
using AgentsTray.MachineHost.Errors;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Toolkit;

/// <summary>
///     The shared toolkit of a desktop's backend (docs/protocol/methods.md, Toolkit) over <see cref="ToolkitHost" />; a
///     backend without it (a screenshot run) has none and refuses to enable it. A subscription of a server joins the
///     toolkit with stage K5 of docs/shared-toolkit/PLAN.md; until then only this computer's take part.
/// </summary>
internal sealed class ToolkitApi(ToolkitHost? host) : IToolkitApi
{
    public event EventHandler<ToolkitInfo>? Changed
    {
        add
        {
            if (host is not null) host.Changed += value;
        }
        remove
        {
            if (host is not null) host.Changed -= value;
        }
    }

    public Task<ToolkitInfo> InfoAsync(CancellationToken cancel = default)
    {
        return Task.FromResult(host?.Info ?? new ToolkitInfo());
    }

    /// <summary>Reads every connected folder: on the thread pool.</summary>
    public Task<ToolkitPreviewInfo> MergePreviewAsync(string? machineId, string? joining,
        IReadOnlyDictionary<string, string>? choices, CancellationToken cancel = default)
    {
        if (host is null) return Task.FromException<ToolkitPreviewInfo>(NoToolkit());
        if (!IsLocal(machineId)) return Task.FromException<ToolkitPreviewInfo>(ServersLater());

        return BackendErrors.OffThread(() => host.Preview(joining, choices), cancel);
    }

    public Task<ToolkitMergeResult> EnableAsync(IReadOnlyDictionary<string, string> choices,
        CancellationToken cancel = default)
    {
        return host is null
            ? Task.FromException<ToolkitMergeResult>(NoToolkit())
            : BackendErrors.RunAsync(() => Task.Run(() => host.EnableAsync(choices), cancel));
    }

    public Task<ToolkitInfo> DisableAsync(CancellationToken cancel = default)
    {
        return host is null
            ? Task.FromException<ToolkitInfo>(NoToolkit())
            : BackendErrors.RunAsync(() => Task.Run(host.DisableAsync, cancel));
    }

    public Task<ToolkitInfo> ResolveAsync(IReadOnlyDictionary<string, string> choices, CancellationToken cancel = default)
    {
        return host is null
            ? Task.FromException<ToolkitInfo>(NoToolkit())
            : BackendErrors.RunAsync(() => Task.Run(() => host.ResolveAsync(choices), cancel));
    }

    internal static bool IsLocal(string? machineId)
    {
        return MachineRouter.IsLocal(machineId);
    }

    internal static BackendException ServersLater()
    {
        return new BackendException(BackendErrorCode.Unsupported,
            "A server's subscriptions do not take part in the shared toolkit yet.");
    }

    private static BackendException NoToolkit()
    {
        return new BackendException(BackendErrorCode.Unsupported, "This backend keeps no shared toolkit.");
    }
}
