using System.Collections.Concurrent;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using AgentsToolkit.Core.Services.Remote.Ssh;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     The local backend's Mutagen (decisions 15, 16; docs/remote-agents/measurements/s4-s5-folders.md): downloaded on first
///     use, its ssh shim in place, its daemon the backend's child under the tray's own data folder (started while a
///     mapping exists, stopped with the backend or when the last mapping goes), and the sessions as its last list showed
///     them. One at a time makes it ready; the others wait for that.
/// </summary>
/// <param name="overrideFolder">The archive's folder for tests and offline use (<see cref="MutagenVariables.ArchivesOverride" />).</param>
internal sealed class MutagenHost(
    string mutagenDir,
    string sshConfig,
    string cli,
    HostOs os,
    string? overrideFolder,
    ILoggerFactory loggers) : IDisposable
{
    /// <summary>The download's bytes so far and the total, while one goes on.</summary>
    public (long Bytes, long Total)? Download { get; private set; }

    /// <summary>
    ///     Mutagen is in place (an earlier run downloaded it): only then can a session of an earlier run be stored in the
    ///     data folder, to resume with the next daemon.
    /// </summary>
    public bool IsInstalled =>
        MutagenRelease.ForThisComputer() is { } archive && new MutagenFiles(mutagenDir, archive).IsInstalled();

    /// <summary>The CLI with the tray's environment; null before the first <see cref="EnsureReadyAsync" />.</summary>
    public MutagenCli? Cli { get; private set; }

    /// <summary>The shim's ssh (git's <c>GIT_SSH</c>) and the variables the exchange's git needs.</summary>
    public IReadOnlyDictionary<string, string?> GitEnvironment { get; private set; } = new Dictionary<string, string?>();

    /// <summary>The names under Mutagen's staging folder here that got an entry since they were last asked for.</summary>
    private readonly ConcurrentDictionary<string, bool> _received = new(StringComparer.Ordinal);

    private readonly SemaphoreSlim _ready = new(1, 1);
    private readonly ILogger _logger = loggers.CreateLogger<MutagenHost>();
    private volatile bool _answered;
    private MutagenDaemon? _daemon;
    private FileSystemWatcher? _staging;

    public void Dispose()
    {
        _staging?.Dispose();
        _daemon?.Dispose();
        _ready.Dispose();
    }

    /// <summary>Mutagen installed, its shim written, its daemon running.</summary>
    /// <param name="changed">Called when the download's progress changes.</param>
    /// <exception cref="MutagenException">Why it is not.</exception>
    public async Task EnsureReadyAsync(Action changed, CancellationToken cancel)
    {
        await _ready.WaitAsync(cancel).ConfigureAwait(false);
        try
        {
            var archive = MutagenRelease.ForThisComputer() ??
                          throw new MutagenException(MutagenFailureKind.Unsupported,
                              $"Mutagen {MutagenRelease.Version} has no build for {os} on this architecture.");
            var files = new MutagenFiles(mutagenDir, archive);
            await new MutagenInstaller(files, overrideFolder, _logger).EnsureAsync((bytes, total) =>
            {
                Download = (bytes, total ?? archive.Bytes);
                changed();
            }, cancel).ConfigureAwait(false);
            Download = null;
            await Task.Run(() => StartDaemon(files), cancel).ConfigureAwait(false);
        }
        finally
        {
            Download = null;
            _ready.Release();
        }
    }

    /// <summary>The daemon stopped (no mapping is left); started again by the next <see cref="EnsureReadyAsync" />.</summary>
    public void StopDaemon()
    {
        _answered = false;
        _daemon?.Stop();
    }

    /// <summary>Every session of the tray's daemon; empty when it is not running.</summary>
    /// <exception cref="MutagenException">The daemon does not answer.</exception>
    public IReadOnlyList<MutagenSession> Sessions()
    {
        return Running && Cli is { } cli ? cli.List() : [];
    }

    /// <summary>
    ///     Whether this computer received a file of the session since this was last asked: Mutagen stages what a side
    ///     receives in a folder of its data folder named after the session, and that folder got an entry. A look at the
    ///     session list every second or two misses a short receiving; the folder's watcher does not.
    /// </summary>
    public bool TakeReceived(string sessionId)
    {
        if (sessionId.Length == 0) return false;

        var received = false;
        foreach (var name in _received.Keys.Where(name => name.StartsWith(sessionId, StringComparison.Ordinal)))
            received |= _received.TryRemove(name, out _);
        return received;
    }

    /// <summary>What a settings page shows of Mutagen: read as it stands, nothing started.</summary>
    /// <param name="owner">The mapping a session keeps in step; null for a session no mapping owns.</param>
    public MutagenInfo Info(Func<MutagenSession, FolderMappingKey?> owner)
    {
        var archive = MutagenRelease.ForThisComputer();
        var files = archive is null ? null : new MutagenFiles(mutagenDir, archive);
        IReadOnlyList<MutagenSession> sessions = [];
        string? error = archive is null
            ? $"Mutagen {MutagenRelease.Version} has no build for {os} on this architecture."
            : null;
        try
        {
            sessions = Sessions();
        }
        catch (MutagenException failed)
        {
            error = failed.Message;
        }

        return new MutagenInfo(MutagenRelease.Version)
        {
            Installed = files?.IsInstalled() == true,
            Executable = files?.Executable ?? "",
            DataFolder = files?.DataDir ?? Path.Combine(mutagenDir, "data"),
            DaemonRunning = Running,
            Error = error,
            Sessions = sessions.Select(session =>
            {
                var mapping = owner(session);
                return new MutagenSessionInfo(session.Name, session.Identifier, session.Status)
                {
                    MachineId = mapping?.MachineId,
                    LocalFolder = mapping?.LocalFolder,
                    Paused = session.Paused,
                    ServerConnected = session.Beta.Connected,
                    SuccessfulCycles = session.SuccessfulCycles,
                    Conflicts = session.Conflicts.Count,
                    LocalFiles = session.Alpha.Files,
                    LocalBytes = session.Alpha.TotalFileSize,
                    ServerFiles = session.Beta.Files,
                    ServerBytes = session.Beta.TotalFileSize,
                    LastError = session.LastError
                };
            }).ToList()
        };
    }

    /// <summary>The daemon runs and answered once (a daemon starting answers no list yet).</summary>
    public bool Running => _answered && _daemon is { Running: true };

    private void StartDaemon(MutagenFiles files)
    {
        if (Running) return;

        var ssh = SshExecutable.Find(SshExecutable.Ssh) ??
                  throw new MutagenException(MutagenFailureKind.ShimMissing, "No ssh was found on this computer.");
        var shim = new SshShim(os, cli, files.UnixShimDir);
        shim.Ensure(sshConfig, ssh, SshExecutable.Find("scp"));
        var environment = MutagenVariables.For(files, shim.Folder, sshConfig, ssh);
        var cliRunner = new MutagenCli(files, environment, limit => new ProcessCommandRunner(limit),
            Path.Combine(mutagenDir, "configs"));
        Cli = cliRunner;
        GitEnvironment = MutagenVariables.ForGit(shim.Ssh, sshConfig, ssh);
        _daemon ??= new MutagenDaemon(files, environment, cliRunner, loggers.CreateLogger<MutagenDaemon>());
        _daemon.Ensure();
        _answered = true;
        WatchStaging(files);
    }

    /// <summary>
    ///     Mutagen's staging folder on this computer watched (once): a new entry under <c>&lt;session&gt;_&lt;side&gt;</c> means
    ///     that session receives files here. A watcher that cannot start only loses that hint.
    /// </summary>
    private void WatchStaging(MutagenFiles files)
    {
        if (_staging is not null) return;

        var root = Path.Combine(files.DataDir, "staging");
        try
        {
            Directory.CreateDirectory(root);
            var watcher = new FileSystemWatcher(root)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName
            };
            watcher.Created += (_, change) => Received(root, change.FullPath);
            watcher.Renamed += (_, change) => Received(root, change.FullPath);
            watcher.EnableRaisingEvents = true;
            _staging = watcher;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
                                          or PlatformNotSupportedException)
        {
            _logger.LogWarning("folders: Mutagen's staging folder {Folder} is not watched: {Message}", root,
                error.Message);
        }
    }

    private void Received(string root, string path)
    {
        var first = Path.GetRelativePath(root, path)
            .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
        if (first.Length > 0 && first != "." && first != "..") _received[first] = true;
    }
}
