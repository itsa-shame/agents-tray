namespace AgentsToolkit.Backend.Toolkit;

/// <summary>
///     Watches the connected folders' toolkit paths (docs/shared-toolkit/PLAN.md, K4) and calls back once they are
///     quiet for a while after a change. A folder is watched with everything below it; a file, in its folder; a path not
///     there yet, by its nearest folder that is, for the name it will take. A watch that loses events (its buffer
///     overflowed) calls back too: a pass reads everything anyway.
/// </summary>
/// <param name="quiet">How long after the last change the callback comes.</param>
/// <param name="changed">Runs on a timer's thread.</param>
internal sealed class ToolkitWatch(TimeSpan quiet, Action changed) : IDisposable
{
    private readonly Lock _gate = new();
    private readonly List<FileSystemWatcher> _watchers = [];
    private IReadOnlyList<Target> _targets = [];
    private Timer? _timer;

    public void Dispose()
    {
        lock (_gate)
        {
            StopWatchers();
            _timer?.Dispose();
            _timer = null;
        }
    }

    /// <summary>Watches these paths from now on in place of the ones before; nothing when they are the same.</summary>
    public void Watch(IReadOnlyList<string> paths)
    {
        var targets = paths.Select(TargetOf).OfType<Target>().Distinct().ToList();
        lock (_gate)
        {
            if (targets.SequenceEqual(_targets)) return;

            StopWatchers();
            _targets = targets;
            foreach (var target in targets) _watchers.Add(Start(target));
        }
    }

    private FileSystemWatcher Start(Target target)
    {
        var watcher = new FileSystemWatcher(target.Folder)
        {
            Filter = target.Name ?? "",
            IncludeSubdirectories = target.Name is null,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite |
                           NotifyFilters.Size,
            InternalBufferSize = 64 * 1024
        };
        watcher.Changed += (_, _) => Bump();
        watcher.Created += (_, _) => Bump();
        watcher.Deleted += (_, _) => Bump();
        watcher.Renamed += (_, _) => Bump();
        watcher.Error += (_, _) => Bump();
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    /// <summary>The callback comes <c>quiet</c> after the last change.</summary>
    private void Bump()
    {
        lock (_gate)
        {
            _timer?.Dispose();
            _timer = new Timer(_ => changed(), null, quiet, Timeout.InfiniteTimeSpan);
        }
    }

    private void StopWatchers()
    {
        foreach (var watcher in _watchers) watcher.Dispose();
        _watchers.Clear();
        _targets = [];
    }

    /// <summary>What watches a path: the folder itself, or a name in the nearest folder that is there; null when none is.</summary>
    private static Target? TargetOf(string path)
    {
        var full = Path.GetFullPath(path);
        if (Directory.Exists(full)) return new Target(full, null);

        var parent = Path.GetDirectoryName(full);
        var name = Path.GetFileName(full);
        while (parent is not null && !Directory.Exists(parent))
        {
            name = Path.GetFileName(parent);
            parent = Path.GetDirectoryName(parent);
        }

        return parent is null ? null : new Target(parent, name);
    }

    /// <summary>A folder watched with everything below it (<see cref="Name" /> null), or for one name in it.</summary>
    private sealed record Target(string Folder, string? Name);
}
