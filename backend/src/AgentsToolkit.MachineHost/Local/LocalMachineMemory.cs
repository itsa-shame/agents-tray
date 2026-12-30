using System.Runtime.InteropServices;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Client;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>
///     This machine's part of the shared memory where the store runs on another computer (a server:
///     <see cref="LocalMachineOptions.MemoryClient" />): the store's build in the machine's own data folder, the link's
///     files, the routes in the home folder, and the entries of the machine's subscriptions, which follow the link
///     (<see cref="MemoryConnections" />). On the computer that runs the store this is no part of it.
/// </summary>
/// <param name="connections">The machine's subscription folders, enabled by the link; null where it is no client.</param>
/// <param name="home">The home folder the store's hooks look for their marker in (the service user's).</param>
public sealed class LocalMachineMemory(
    LocalMachineOptions options,
    AppState state,
    IMemoryConnections? connections,
    string home,
    ILogger<LocalMachineMemory> logger) : IMachineMemory
{
    private readonly MemoryFiles? _files = FilesFor(options, state);

    public async Task<MachineMemory> StateAsync(CancellationToken cancel)
    {
        if (_files is not { } files) return MachineMemory.None;

        var port = MemoryClientLink.Port(files);
        var reachable = port is { } linked && await MemoryHealth.AnswersAsync(linked, cancel).ConfigureAwait(false);
        return new MachineMemory(files.IsInstalled() ? MemoryRelease.Version : null, port is not null, reachable)
        {
            Archive = files.Archive.FileName
        };
    }

    public Task<MachineMemory> InstallAsync(string stagedFolder, CancellationToken cancel)
    {
        return BackendErrors.RunAsync(async () =>
        {
            var files = Files();
            await new MemoryInstaller(files, stagedFolder, logger).EnsureAsync((_, _) => { }, cancel).ConfigureAwait(false);
            SharedFileCleanup(Path.Combine(stagedFolder, files.Archive.FileName));
            logger.LogInformation("memory: the store's build {Version} is in place", MemoryRelease.Version);
            return await StateAsync(cancel).ConfigureAwait(false);
        });
    }

    public Task<MachineMemory> ConnectAsync(int port, string? key, IReadOnlyList<MemoryRoute> routes,
        CancellationToken cancel)
    {
        return BackendErrors.RunAsync(async () =>
        {
            var files = Files();
            if (port is <= 0 or > 65_535 || key is { Length: 0 })
                throw new ArgumentException("A link needs a port and a key.");

            if (key is not null)
                MemoryClientLink.Write(files, port, key);
            else if (!MemoryClientLink.Move(files, port))
                throw new ArgumentException("This machine holds no key to keep.");
            ApplyRoutes(routes);
            connections?.Reconcile();
            logger.LogInformation("memory: linked to the store through port {Port} ({Routes} routes)", port, routes.Count);
            return await StateAsync(cancel).ConfigureAwait(false);
        });
    }

    public Task SetRoutesAsync(IReadOnlyList<MemoryRoute> routes, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() =>
        {
            Files();
            ApplyRoutes(routes);
            return true;
        }, cancel);
    }

    public Task<MachineMemory> DisconnectAsync(CancellationToken cancel)
    {
        return BackendErrors.RunAsync(async () =>
        {
            var files = Files();
            MemoryClientLink.Remove(files);
            ApplyRoutes([]);
            connections?.Reconcile();
            logger.LogInformation("memory: the link to the store was removed");
            return await StateAsync(cancel).ConfigureAwait(false);
        });
    }

    /// <summary>The routes in the home folder's marker; one a person made there is left, and said.</summary>
    private void ApplyRoutes(IReadOnlyList<MemoryRoute> routes)
    {
        if (!MemoryRoutesFile.Apply(home, routes))
            logger.LogWarning(
                "memory: {File} is not the tray's; the folder copies keep their own project names",
                Path.Combine(home, MemoryRoutesFile.Name));
    }

    private void SharedFileCleanup(string archive)
    {
        try
        {
            File.Delete(archive);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("memory: the uploaded archive {File} could not be removed: {Message}", archive,
                error.Message);
        }
    }

    /// <exception cref="BackendException">This machine is no client of another computer's store, or has no build of it.</exception>
    private MemoryFiles Files()
    {
        return _files ?? throw new BackendException(BackendErrorCode.Unsupported, options.MemoryClient
            ? $"The shared memory's store has no build for {options.Os} on this architecture."
            : "This computer runs the shared memory's store itself.");
    }

    private static MemoryFiles? FilesFor(LocalMachineOptions options, AppState state)
    {
        return options.MemoryClient && MemoryRelease.For(options.Os, RuntimeInformation.OSArchitecture) is { } archive
            ? new MemoryFiles(state.Paths.MemoryDir, archive)
            : null;
    }
}
