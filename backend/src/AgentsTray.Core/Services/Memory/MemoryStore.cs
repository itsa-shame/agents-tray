using System.Diagnostics;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Memory.Models;
using AgentsTray.Core.Services.Memory.Store;
using AgentsTray.Domain.Memory;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.Memory;

/// <summary>
///     <see cref="IMemoryStore" /> over ai-memory in <c>&lt;data&gt;/memory</c>: the installer, the setup of its data
///     folder and its server. A system the store has no build for refuses with <see cref="MemoryProblem.Unsupported" />.
/// </summary>
/// <param name="memoryDir"><see cref="Paths.AppPaths.MemoryDir" />.</param>
/// <param name="archive">The build for this computer; null where there is none.</param>
/// <param name="overrideFolder">The archive's folder for tests and offline use (<see cref="MemoryVariables.ArchivesOverride" />).</param>
public sealed class MemoryStore(
    string memoryDir,
    MemoryArchive? archive,
    HostOs os,
    string? overrideFolder,
    ILoggerFactory loggers) : IMemoryStore
{
    public string Version => MemoryRelease.Version;

    public bool Installed => _files?.IsInstalled() == true;

    public bool Running => _server?.Running == true;

    public string Executable => _files?.Executable ?? "";

    public string DataFolder => _files?.DataDir ?? Path.Combine(memoryDir, "data");

    public int? Port { get; private set; }

    public event EventHandler? Exited;

    /// <summary>How long the init may take (it makes the database).</summary>
    private static readonly TimeSpan InitLimit = TimeSpan.FromSeconds(60);

    /// <summary>How long a started server may take to answer (the first start migrates its database).</summary>
    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(30);

    private readonly MemoryFiles? _files = archive is null ? null : new MemoryFiles(memoryDir, archive);
    private readonly ILogger _logger = loggers.CreateLogger<MemoryStore>();
    private MemoryServer? _server;

    public void Dispose()
    {
        _server?.Dispose();
    }

    public Task InstallAsync(Action<long, long> progress, CancellationToken cancel)
    {
        var files = Files();
        return new MemoryInstaller(files, overrideFolder, _logger)
            .EnsureAsync((bytes, total) => progress(bytes, total ?? files.Archive.Bytes), cancel);
    }

    public async Task StartAsync(CancellationToken cancel)
    {
        var files = Files();
        if (_server is null)
        {
            _server = new MemoryServer(files, loggers.CreateLogger<MemoryServer>());
            _server.Exited += (_, _) =>
            {
                Port = null;
                Exited?.Invoke(this, EventArgs.Empty);
            };
        }

        if (_server.Running && Port is not null) return;

        var port = await Task.Run(() => new MemorySetup(files, new ProcessCommandRunner(InitLimit))
            .Prepare(MemoryPorts.IsFree, MemoryPorts.Free), cancel).ConfigureAwait(false);
        _server.Start(port);
        var waited = Stopwatch.StartNew();
        while (!await MemoryHealth.AnswersAsync(port, cancel).ConfigureAwait(false))
        {
            if (!_server.Running)
                throw new MemoryException(MemoryProblem.Start, "The store ended right after its start.");
            if (waited.Elapsed > AnswerLimit)
            {
                _server.Stop();
                throw new MemoryException(MemoryProblem.Start, "The store does not answer.");
            }

            await Task.Delay(200, cancel).ConfigureAwait(false);
        }

        Port = port;
    }

    public void Stop()
    {
        Port = null;
        _server?.Stop();
    }

    public long? DataBytes()
    {
        try
        {
            var folder = new DirectoryInfo(DataFolder);
            return folder.Exists
                ? folder.EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
                    .Sum(file => file.Length)
                : 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private MemoryFiles Files()
    {
        return _files ?? throw new MemoryException(MemoryProblem.Unsupported,
            $"The shared memory's store {MemoryRelease.Version} has no build for {os} on this architecture.");
    }
}
