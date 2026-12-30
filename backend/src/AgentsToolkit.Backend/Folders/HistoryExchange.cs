using System.Globalization;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Services.FolderSync.Copies;
using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.FolderSync.History;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     One history exchange of a mapping (decision 17; docs/remote-agents/measurements/s4-s5-folders.md, S5): both sides'
///     refs read, <see cref="RefExchange.Plan" />, the objects pushed into the copy's <c>refs/agents-tray/in/</c> and
///     fetched into <c>refs/agents-tray/&lt;machine&gt;/</c> here, the moves on each side guarded by the base, the base
///     settled. A ref changed on both sides is a diverged problem and moves nowhere; the server's value of a diverged branch
///     stays here under <c>refs/agents-tray/&lt;machine&gt;/heads/…</c> to merge from. Nothing runs while a rebase, merge,
///     cherry-pick or revert is open on either side.
/// </summary>
internal sealed class HistoryExchange(GitRunner git, MachineRouter router, TimeProvider time)
{
    /// <summary>A large first push may take long; the server's own calls are quick.</summary>
    private static readonly TimeSpan ServerLimit = TimeSpan.FromMinutes(2);

    private const string KeptPrefix = "refs/agents-tray/kept/";

    /// <exception cref="BackendException">The server is not connected or did not answer.</exception>
    /// <exception cref="Core.Services.FolderSync.Models.GitException">Git failed here.</exception>
    public async Task<ExchangeResult> RunAsync(FolderMapping mapping, bool settleCopy, CancellationToken cancel)
    {
        var context = Context(mapping);
        var here = await Task.Run(context.Local.Refs, cancel).ConfigureAwait(false);
        var there = await Copies(mapping).RefsAsync(context.Name).ConfigureAwait(false);
        if ((here.Busy ?? there.Busy) is { } busy)
            return ExchangeResult.Waiting(mapping.ExchangedRefs,
                $"{busy} is open {(here.Busy is not null ? "here" : "on the server")}");

        var plan = RefExchange.Plan(mapping.ExchangedRefs, here.Refs, Valid(there.Refs));
        await Task.Run(() => Transfer(context, plan), cancel).ConfigureAwait(false);
        var serverMoves = plan.ToServer.Count > 0 || settleCopy
            ? await Copies(mapping).MoveRefsAsync(context.Name, plan.ToServer).ConfigureAwait(false)
            : new RefMovesOutcome([], []);
        var localMoves = await Task.Run(() => context.Local.Move(plan.ToLocal), cancel).ConfigureAwait(false);
        await Task.Run(() => KeepDiverged(context, plan), cancel).ConfigureAwait(false);
        var exchanged = RefExchange.Settled(plan, mapping.ExchangedRefs, [.. serverMoves.Refused, .. localMoves.Refused]);
        var problems = plan.Diverged.Select(diverged =>
            new FolderProblem(FolderProblemKind.Diverged, $"{diverged.Ref} moved on both sides")
                { Ref = diverged.Ref, Local = diverged.Local, Server = diverged.Server }).ToList();
        // A ref moved on the server came from here, and the other way round.
        FolderSource? source = (serverMoves.Moved.Count > 0, localMoves.Moved.Count > 0) switch
        {
            (true, true) => FolderSource.Both,
            (true, false) => FolderSource.Local,
            (false, true) => FolderSource.Server,
            _ => null
        };
        return new ExchangeResult(exchanged, problems, source);
    }

    /// <summary>
    ///     A diverged ref resolved: the losing side's ref moved to the winner's value (its own kept under
    ///     <c>refs/agents-tray/kept/&lt;time&gt;/</c> there), the base set to that value.
    /// </summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.InvalidArgument" />: the ref is not diverged now.</exception>
    public async Task<IReadOnlyDictionary<string, string>> ResolveAsync(FolderMapping mapping, string name, FolderKeep keep,
        CancellationToken cancel)
    {
        var context = Context(mapping);
        var here = (await Task.Run(context.Local.Refs, cancel).ConfigureAwait(false)).Refs.GetValueOrDefault(name);
        var there = (await Copies(mapping).RefsAsync(context.Name).ConfigureAwait(false)).Refs.GetValueOrDefault(name);
        if (here == there)
            throw new BackendException(BackendErrorCode.InvalidArgument, $"{name} is the same on both sides.");

        var stamp = KeptPrefix + time.GetUtcNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "/";
        var winner = keep == FolderKeep.Local ? here : there;
        if (keep == FolderKeep.Local)
        {
            await Task.Run(() => new GitTransport(git).Push(context.Local.Folder, context.Url, Objects([winner])), cancel)
                .ConfigureAwait(false);
            List<RefMove> moves = [new RefMove(name) { From = there, To = here }];
            if (IsObject(there)) moves.Insert(0, new RefMove(stamp + name) { To = there });
            var outcome = await Copies(mapping).MoveRefsAsync(context.Name, moves).ConfigureAwait(false);
            if (outcome.Refused.Contains(name))
                throw new BackendException(BackendErrorCode.Failed, $"{name} changed on the server meanwhile; try again.");
        }
        else
        {
            await Task.Run(() => TakeServers(context, name, here, there, stamp), cancel).ConfigureAwait(false);
        }

        var exchanged = new Dictionary<string, string>(mapping.ExchangedRefs, StringComparer.Ordinal);
        if (winner is null) exchanged.Remove(name);
        else exchanged[name] = winner;
        return exchanged;
    }

    private void TakeServers(ExchangeContext context, string name, string? here, string? there, string stamp)
    {
        if (IsObject(there)) new GitTransport(git).Fetch(context.Local.Folder, context.Url, [$"+{name}:{context.Tray}{Short(name)}"]);
        if (IsObject(here)) context.Local.SetRef(stamp + name, here!);
        var outcome = context.Local.Move([new RefMove(name) { From = here, To = there }]);
        if (outcome.Refused.Contains(name))
            throw new BackendException(BackendErrorCode.Failed, $"{name} changed here meanwhile; try again.");
    }

    /// <summary>The objects each side lacks: pushed into the copy's incoming refs, fetched into the tray's here.</summary>
    private void Transfer(ExchangeContext context, ExchangePlan plan)
    {
        var transport = new GitTransport(git);
        transport.Push(context.Local.Folder, context.Url, Objects(plan.ToServer.Select(move => move.To)));
        context.Local.DeleteRefs(context.Tray);
        var wanted = plan.ToLocal.Where(move => IsObject(move.To)).Select(move => move.Ref)
            .Concat(plan.Diverged.Where(diverged => IsObject(diverged.Server)).Select(diverged => diverged.Ref))
            .Distinct(StringComparer.Ordinal)
            .Select(name => $"+{name}:{context.Tray}{Short(name)}")
            .ToList();
        transport.Fetch(context.Local.Folder, context.Url, wanted);
    }

    /// <summary>Only the server's values of diverged refs stay in the tray's namespace (to merge from).</summary>
    private static void KeepDiverged(ExchangeContext context, ExchangePlan plan)
    {
        var kept = plan.Diverged.Where(diverged => IsObject(diverged.Server))
            .ToDictionary(diverged => context.Tray + Short(diverged.Ref), diverged => diverged.Server!);
        context.Local.DeleteRefs(context.Tray);
        foreach (var (name, value) in kept) context.Local.SetRef(name, value);
    }

    /// <summary>
    ///     The server's refs as this side takes them: names git's way, values object ids (a <c>HEAD</c> also
    ///     <c>ref:refs/…</c>); anything else a server answered is left out rather than given to git here.
    /// </summary>
    private static Dictionary<string, string> Valid(IReadOnlyDictionary<string, string> refs)
    {
        return refs.Where(entry => FolderMapping.IsRef(entry.Key) &&
                                   (FolderMapping.IsObjectId(entry.Value) ||
                                    (entry.Key == CopyRefs.Head &&
                                     entry.Value.StartsWith(CopyRefs.SymbolicPrefix, StringComparison.Ordinal) &&
                                     FolderMapping.IsRef(entry.Value[CopyRefs.SymbolicPrefix.Length..]))))
            .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);
    }

    private static List<string> Objects(IEnumerable<string?> values)
    {
        return values.Where(IsObject).Distinct(StringComparer.Ordinal)
            .Select((value, index) => $"+{value}:{ServerCopies.IncomingRefs}{index}").ToList();
    }

    private static bool IsObject(string? value)
    {
        return FolderMapping.IsObjectId(value);
    }

    /// <summary><c>refs/heads/main</c> → <c>heads/main</c>; <c>HEAD</c> stays.</summary>
    private static string Short(string name)
    {
        return name.StartsWith("refs/", StringComparison.Ordinal) ? name[5..] : name;
    }

    private ExchangeContext Context(FolderMapping mapping)
    {
        return new ExchangeContext(new GitRepository(mapping.LocalFolder, git), Path.GetFileName(mapping.ServerFolder),
            GitTransport.Url(SshConfigText.HostOf(mapping.MachineId), mapping.ServerFolder),
            $"refs/agents-tray/{mapping.MachineId}/");
    }

    /// <summary>The mapping's server, asked about its copies with the exchange's time limit.</summary>
    private ServerMachineCopies Copies(FolderMapping mapping)
    {
        return router.Server(mapping.MachineId).CopiesWithin(ServerLimit);
    }

    private sealed record ExchangeContext(GitRepository Local, string Name, string Url, string Tray);
}
