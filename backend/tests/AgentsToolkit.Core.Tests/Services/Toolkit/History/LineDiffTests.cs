using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Tests.Services.Toolkit.History;

/// <summary>The history's line diff (docs/toolkit-history/PLAN.md, T7).</summary>
public class LineDiffTests
{
    private const ToolkitDiffLineKind C = ToolkitDiffLineKind.Context;
    private const ToolkitDiffLineKind A = ToolkitDiffLineKind.Added;
    private const ToolkitDiffLineKind R = ToolkitDiffLineKind.Removed;

    [Theory]
    [InlineData("", "")]
    [InlineData("один\nдва\n", "один\nдва\n")]
    [InlineData("один\r\nдва\r\n", "один\nдва\n")]
    [InlineData("один\nдва", "один\nдва\n")]
    public void The_same_lines_give_no_hunk(string before, string after)
    {
        Assert.Empty(LineDiff.Of(before, after));
    }

    [Fact]
    public void A_new_text_is_all_added()
    {
        var hunk = Assert.Single(LineDiff.Of("", "один\nдва\n"));

        Assert.Equal((1, 1), (hunk.OldStart, hunk.NewStart));
        Assert.Equal([(A, "один"), (A, "два")], Lines(hunk));
    }

    [Fact]
    public void A_removed_text_is_all_removed()
    {
        var hunk = Assert.Single(LineDiff.Of("один\nдва\n", ""));

        Assert.Equal([(R, "один"), (R, "два")], Lines(hunk));
    }

    [Fact]
    public void A_changed_line_comes_with_three_lines_around_it()
    {
        var before = Numbered(1, 10);
        var after = before.Replace("5\n", "пять\n", StringComparison.Ordinal);

        var hunk = Assert.Single(LineDiff.Of(before, after));

        Assert.Equal((2, 2), (hunk.OldStart, hunk.NewStart));
        Assert.Equal([(C, "2"), (C, "3"), (C, "4"), (R, "5"), (A, "пять"), (C, "6"), (C, "7"), (C, "8")], Lines(hunk));
    }

    [Fact]
    public void A_moved_line_is_one_removal_and_one_addition()
    {
        var hunks = LineDiff.Of("a\nb\nc\nd\n", "b\nc\nd\na\n");

        var lines = hunks.SelectMany(Lines).ToList();
        Assert.Equal(1, lines.Count(line => line.Kind == R));
        Assert.Equal(1, lines.Count(line => line.Kind == A));
        Assert.Equal((R, "a"), lines.First());
        Assert.Equal((A, "a"), lines.Last());
    }

    [Fact]
    public void Changes_far_apart_are_two_hunks_and_close_ones_one()
    {
        var before = Numbered(1, 30);
        var far = before.Replace("\n3\n", "\nтри\n", StringComparison.Ordinal)
            .Replace("\n25\n", "\nдвадцать пять\n", StringComparison.Ordinal);
        var close = before.Replace("\n3\n", "\nтри\n", StringComparison.Ordinal)
            .Replace("\n9\n", "\nдевять\n", StringComparison.Ordinal);

        var two = LineDiff.Of(before, far);
        var one = LineDiff.Of(before, close);

        Assert.Equal(2, two.Count);
        Assert.Equal((22, 22), (two[1].OldStart, two[1].NewStart));
        Assert.Single(one);
    }

    [Fact]
    public void Lines_added_at_the_end_are_numbered_after_the_old_ones()
    {
        var hunk = Assert.Single(LineDiff.Of(Numbered(1, 10), Numbered(1, 12)));

        Assert.Equal((8, 8), (hunk.OldStart, hunk.NewStart));
        Assert.Equal([(C, "8"), (C, "9"), (C, "10"), (A, "11"), (A, "12")], Lines(hunk));
    }

    [Fact]
    public void A_diff_past_the_edit_limit_shows_the_middle_removed_and_added_whole()
    {
        var before = "начало\n" + Numbered(1, 1500) + "конец\n";
        var after = "начало\n" + Numbered(5001, 6500) + "конец\n";

        var hunk = Assert.Single(LineDiff.Of(before, after));

        Assert.Equal(1500, hunk.Lines.Count(line => line.Kind == R));
        Assert.Equal(1500, hunk.Lines.Count(line => line.Kind == A));
        Assert.Equal((C, "начало"), Lines(hunk).First());
        Assert.Equal((C, "конец"), Lines(hunk).Last());
    }

    [Fact]
    public void Applying_the_hunks_gives_the_new_text()
    {
        var before = "a\nb\nc\nd\ne\nf\ng\nh\n";
        var after = "a\nx\nc\nd\ne\nf\ny\nh\ni\n";

        var rebuilt = Apply(LineDiff.Lines(before), LineDiff.Of(before, after));

        Assert.Equal(LineDiff.Lines(after), rebuilt);
    }

    private static List<string> Apply(IReadOnlyList<string> before, IReadOnlyList<ToolkitDiffHunk> hunks)
    {
        var result = new List<string>();
        var next = 0;
        foreach (var hunk in hunks)
        {
            result.AddRange(before.Skip(next).Take(hunk.OldStart - 1 - next));
            next = hunk.OldStart - 1;
            foreach (var line in hunk.Lines)
                if (line.Kind == A) result.Add(line.Text);
                else
                {
                    if (line.Kind == C) result.Add(before[next]);
                    next++;
                }
        }

        result.AddRange(before.Skip(next));
        return result;
    }

    private static string Numbered(int first, int last)
    {
        return string.Concat(Enumerable.Range(first, last - first + 1).Select(number => number + "\n"));
    }

    private static IEnumerable<(ToolkitDiffLineKind Kind, string Text)> Lines(ToolkitDiffHunk hunk)
    {
        return hunk.Lines.Select(line => (line.Kind, line.Text));
    }
}
