using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Helpers;

/// <summary>
///     Follows one mapping's session from one look at it to the next and tells when a pass that moved something has
///     ended, and which side its changes came from. Mutagen keeps no record of that, so the side is read from where
///     files were being received meanwhile: on the server (this computer is the source), or here (the server is; the
///     caller also says so when Mutagen's staging folder on this computer got a file, which a look every second or two
///     misses). A pass that changed a side's file count or size while no receiving was seen is this computer's: an edit
///     here is by far the usual case, and a deletion on the server cannot be told from it.
/// </summary>
/// <param name="created">
///     The session was just made for a new mapping: its first pass counts, also when it ended before the first look
///     (a small folder is copied within a second). A session found is taken as it is: in step already.
/// </param>
public sealed class SyncPasses(bool created = false)
{
    private const string Watching = "watching";

    private bool _receivedHere;
    private bool _receivedThere;
    private long? _settledCycles = created ? 0 : null;
    private Totals? _settledTotals;

    /// <param name="session">The session as the daemon's list shows it now.</param>
    /// <param name="receivedHere">Whether this computer received a file of the session since the last look.</param>
    /// <returns>The side a pass that just ended took its changes from; null when none ended, or it moved nothing.</returns>
    public FolderSource? Observe(MutagenSession session, bool receivedHere)
    {
        _receivedHere |= receivedHere || session.Alpha.Staging is not null;
        _receivedThere |= session.Beta.Staging is not null;

        if (_settledCycles is null)
        {
            if (session.SuccessfulCycles == 0)
            {
                // A new mapping: its first pass is still to end.
                _settledCycles = 0;
                return null;
            }

            if (!IsSettled(session)) return null;

            // A session of an earlier run, in step already: where this one starts counting.
            Settle(session);
            return null;
        }

        if (!IsSettled(session) || session.SuccessfulCycles <= _settledCycles) return null;

        var moved = _receivedHere || _receivedThere || Totals.Of(session) != _settledTotals;
        FolderSource? source = !moved ? null
            : _receivedHere && _receivedThere ? FolderSource.Both
            : _receivedHere ? FolderSource.Server
            : FolderSource.Local;
        Settle(session);
        return source;
    }

    private static bool IsSettled(MutagenSession session)
    {
        return session.Status == Watching && !session.Paused;
    }

    private void Settle(MutagenSession session)
    {
        _settledCycles = session.SuccessfulCycles;
        _settledTotals = Totals.Of(session);
        _receivedHere = false;
        _receivedThere = false;
    }

    /// <summary>Both sides' files and bytes as their last scans counted them.</summary>
    private sealed record Totals(long LocalFiles, long LocalSize, long ServerFiles, long ServerSize)
    {
        public static Totals Of(MutagenSession session)
        {
            return new Totals(session.Alpha.Files, session.Alpha.TotalFileSize, session.Beta.Files,
                session.Beta.TotalFileSize);
        }
    }
}
