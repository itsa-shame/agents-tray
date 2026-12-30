using AgentsToolkit.Sandbox.Services.Mutagen.Models;
using AgentsToolkit.Sandbox.Storage.Servers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Mutagen;

/// <summary>
///     The Mutagen stand-in's daemon (<c>mutagen daemon run</c>, the tray backend's child): a cycle of every session that
///     is not paused, a few times a second, while its server can be reached and the scenario does not hold the sessions
///     (<see cref="ServerScenario.HoldSync" />); a server that cannot be reached leaves the session connecting with
///     Mutagen's error. It ends when asked (<c>daemon stop</c>) or when its data folder is gone (a sandbox removed).
/// </summary>
public sealed class MutagenDaemonLoop(MutagenStore store, ILogger logger)
{
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(250);

    public async Task<int> RunAsync()
    {
        if (store.DaemonRuns())
        {
            logger.LogError("Error: unable to acquire daemon lock: daemon already running");
            return 1;
        }

        Directory.CreateDirectory(store.Folder);
        File.Delete(store.StopFile);
        await File.WriteAllTextAsync(store.DaemonFile, Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        logger.LogDebug("mutagen daemon: running for {Folder}", store.Folder);
        try
        {
            while (Directory.Exists(store.Folder) && !File.Exists(store.StopFile))
            {
                foreach (var session in store.List().Where(session => !session.Paused)) Cycle(session);
                await Task.Delay(Pause);
            }

            return 0;
        }
        finally
        {
            File.Delete(store.DaemonFile);
            File.Delete(store.StopFile);
            logger.LogDebug("mutagen daemon: stopped");
        }
    }

    private void Cycle(SyncSession session)
    {
        var server = SyncServers.Resolve(session.BetaHost, logger);
        var scenario = server?.Scenario();
        if (server is null || scenario is null || scenario.Connection != ServerReach.Up)
        {
            store.Update(session.Name, now => now with
            {
                BetaConnected = false, Status = "connecting-beta",
                LastError = $"unable to connect to beta: unable to dial agent endpoint: unable to create agent command: {session.BetaHost}: Connection timed out"
            });
            return;
        }

        if (scenario.HoldSync)
        {
            store.Update(session.Name, now => now with { BetaConnected = true, Status = "watching", LastError = null });
            return;
        }

        var asked = session.FlushesAsked;
        var ignores = new IgnoreRules(session.Ignores);
        var alpha = new SyncTree(session.Alpha, ignores);
        var beta = new SyncTree(server.OnDisk(session.BetaPath), ignores);
        using var cycle = store.Cycling(session.Name);
        // Ended, or ended and made anew, since the sessions were listed: its folders are not this cycle's any more.
        if (store.Find(session.Name)?.Identifier != session.Identifier) return;

        Directory.CreateDirectory(beta.Root);
        try
        {
            var (ancestors, conflicts) = SyncCycle.Run(alpha, beta, store.Ancestors(session.Name));
            store.SaveAncestors(session.Name, ancestors);
            var a = alpha.Scan();
            var b = beta.Scan();
            store.Update(session.Name, now => now with
            {
                BetaConnected = true, Status = "watching", LastError = null, SuccessfulCycles = now.SuccessfulCycles + 1,
                Conflicts = conflicts, FlushesDone = Math.Max(now.FlushesDone, asked),
                AlphaFiles = a.Count(pair => pair.Value.Kind == SyncEntry.File), BetaFiles = b.Count(pair => pair.Value.Kind == SyncEntry.File),
                AlphaSize = Size(alpha, a), BetaSize = Size(beta, b)
            });
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A file in use or being written on either side: Mutagen tries again in its next cycle.
            logger.LogDebug(error, "mutagen daemon: {Session}'s cycle did not finish", session.Name);
        }
    }

    private static long Size(SyncTree tree, IReadOnlyDictionary<string, SyncEntry> entries)
    {
        return entries.Where(pair => pair.Value.Kind == SyncEntry.File)
            .Sum(pair => File.Exists(tree.PathOf(pair.Key)) ? new FileInfo(tree.PathOf(pair.Key)).Length : 0);
    }
}
