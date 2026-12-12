using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.FolderSync.Git;
using AgentsTray.Core.Services.FolderSync.Models;
using AgentsTray.Core.Services.FolderSync.Mutagen;
using AgentsTray.Core.Services.Remote.Ssh;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Folders;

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

    private readonly SemaphoreSlim _ready = new(1, 1);
    private readonly ILogger _logger = loggers.CreateLogger<MutagenHost>();
    private volatile bool _answered;
    private MutagenDaemon? _daemon;

    public void Dispose()
    {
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
    }
}
