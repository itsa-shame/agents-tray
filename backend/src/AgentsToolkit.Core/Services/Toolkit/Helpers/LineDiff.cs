using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Helpers;

/// <summary>
///     The lines that differ between two texts, in hunks with unchanged lines around them (docs/toolkit-history/PLAN.md,
///     T7). Myers' shortest edit script over the part between the common start and end; past <see cref="MaxEdits" />
///     edits that part is shown as removed and added whole. Lines are compared without their endings.
/// </summary>
public static class LineDiff
{
    /// <summary>The unchanged lines shown on each side of a change.</summary>
    public const int Context = 3;

    /// <summary>The longest edit script searched; a longer one would keep too much in memory.</summary>
    public const int MaxEdits = 1000;

    private enum Op
    {
        Equal,
        Delete,
        Insert
    }

    /// <summary>No hunk when the lines are the same, whatever their endings.</summary>
    public static IReadOnlyList<ToolkitDiffHunk> Of(string before, string after)
    {
        var (a, b) = (Lines(before), Lines(after));
        return Hunks(Script(a, b), a, b);
    }

    /// <summary>The text's lines without their endings; a last line ending does not start another line.</summary>
    public static IReadOnlyList<string> Lines(string text)
    {
        if (text.Length == 0) return [];

        var lines = text.Split('\n').Select(line => line.EndsWith('\r') ? line[..^1] : line).ToList();
        if (text.EndsWith('\n')) lines.RemoveAt(lines.Count - 1);
        return lines;
    }

    private static List<(Op Op, int A, int B)> Script(IReadOnlyList<string> a, IReadOnlyList<string> b)
    {
        var start = 0;
        while (start < a.Count && start < b.Count && a[start] == b[start]) start++;

        var (endA, endB) = (a.Count, b.Count);
        while (endA > start && endB > start && a[endA - 1] == b[endB - 1]) (endA, endB) = (endA - 1, endB - 1);

        var script = new List<(Op, int, int)>();
        for (var index = 0; index < start; index++) script.Add((Op.Equal, index, index));
        script.AddRange(Middle(a, b, start, endA, endB));
        for (var index = 0; index < a.Count - endA; index++) script.Add((Op.Equal, endA + index, endB + index));
        return script;
    }

    /// <summary>The edit script of <c>a[start..endA]</c> into <c>b[start..endB]</c>.</summary>
    private static IEnumerable<(Op, int, int)> Middle(IReadOnlyList<string> a, IReadOnlyList<string> b, int start,
        int endA, int endB)
    {
        var (n, m) = (endA - start, endB - start);
        var trace = Trace(a, b, start, n, m);
        if (trace is null)
            return Enumerable.Range(start, n).Select(index => (Op.Delete, index, start))
                .Concat(Enumerable.Range(start, m).Select(index => (Op.Insert, endA, index)));

        return Backtrack(trace, n, m).Select(step => (step.Op, start + step.A, start + step.B)).Reverse();
    }

    /// <summary>The furthest point of each diagonal before each step d, from -(d+1) to d+1; null past <see cref="MaxEdits" />.</summary>
    private static List<int[]>? Trace(IReadOnlyList<string> a, IReadOnlyList<string> b, int start, int n, int m)
    {
        var max = n + m;
        var offset = max + 1;
        var v = new int[2 * max + 3];
        var trace = new List<int[]>();
        for (var d = 0; d <= Math.Min(max, MaxEdits); d++)
        {
            trace.Add(v[(offset - d - 1)..(offset + d + 2)]);
            for (var k = -d; k <= d; k += 2)
            {
                var x = k == -d || (k != d && v[offset + k - 1] < v[offset + k + 1])
                    ? v[offset + k + 1]
                    : v[offset + k - 1] + 1;
                var y = x - k;
                while (x < n && y < m && a[start + x] == b[start + y]) (x, y) = (x + 1, y + 1);

                v[offset + k] = x;
                if (x >= n && y >= m) return trace;
            }
        }

        return null;
    }

    /// <summary>The script from the end back to the start, by the trace's points.</summary>
    private static IEnumerable<(Op Op, int A, int B)> Backtrack(List<int[]> trace, int n, int m)
    {
        var (x, y) = (n, m);
        for (var d = trace.Count - 1; d >= 0; d--)
        {
            var v = trace[d];
            int At(int k) => v[k + d + 1];
            var k = x - y;
            var previousK = k == -d || (k != d && At(k - 1) < At(k + 1)) ? k + 1 : k - 1;
            var previousX = At(previousK);
            var previousY = previousX - previousK;
            while (x > previousX && y > previousY)
            {
                (x, y) = (x - 1, y - 1);
                yield return (Op.Equal, x, y);
            }

            if (d > 0)
                yield return x == previousX ? (Op.Insert, x, previousY) : (Op.Delete, previousX, y);

            (x, y) = (previousX, previousY);
        }
    }

    private static List<ToolkitDiffHunk> Hunks(List<(Op Op, int A, int B)> script, IReadOnlyList<string> a,
        IReadOnlyList<string> b)
    {
        var hunks = new List<ToolkitDiffHunk>();
        var index = 0;
        while (index < script.Count)
        {
            var change = script.FindIndex(index, step => step.Op != Op.Equal);
            if (change < 0) break;

            var first = Math.Max(index, change - Context);
            var last = change;
            for (var next = change; next < script.Count; next++)
                if (script[next].Op != Op.Equal) last = next;
                else if (next - last > 2 * Context) break;

            var end = Math.Min(script.Count - 1, last + Context);
            var lines = script.Skip(first).Take(end - first + 1).Select(step => step.Op switch
            {
                Op.Equal => new ToolkitDiffLine(ToolkitDiffLineKind.Context, a[step.A]),
                Op.Delete => new ToolkitDiffLine(ToolkitDiffLineKind.Removed, a[step.A]),
                _ => new ToolkitDiffLine(ToolkitDiffLineKind.Added, b[step.B])
            }).ToList();
            var before = script.Take(first).ToList();
            hunks.Add(new ToolkitDiffHunk(before.Count(step => step.Op != Op.Insert) + 1,
                before.Count(step => step.Op != Op.Delete) + 1, lines));
            index = end + 1;
        }

        return hunks;
    }
}
