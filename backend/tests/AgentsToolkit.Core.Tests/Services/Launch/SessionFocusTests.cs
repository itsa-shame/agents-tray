using AgentsToolkit.Core.Services.Launch.Focus;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class SessionFocusTests
{
    [Theory]
    [InlineData("ttys003\n", "/dev/ttys003")]
    [InlineData("  /dev/ttys012 ", "/dev/ttys012")]
    [InlineData("??", null)]
    [InlineData("", null)]
    [InlineData("tty; rm -rf", null)]
    public void Reads_the_tty_ps_prints(string output, string? expected)
    {
        Assert.Equal(expected, MacSessionFocus.ParseTty(output));
    }

    [Fact]
    public void Macos_tries_terminal_app_then_iterm()
    {
        var runner = new FakeRunner((spec, _) => spec.FileName == "/bin/ps"
            ? FakeRunner.Ok("ttys004\n")
            : FakeRunner.Ok(spec.Arguments.Any(a => a.Contains("iTerm2", StringComparison.Ordinal))
                ? "ok\n"
                : "missing\n"));

        Assert.True(MacSessionFocus.Focus(4242, runner, _ => true));
        Assert.Equal(["-o", "tty=", "-p", "4242"], runner.Calls[0].Spec.Arguments);
        Assert.Equal("/dev/ttys004", runner.Calls[1].Spec.Arguments[^1]);
        Assert.Equal(3, runner.Calls.Count);
    }

    [Fact]
    public void Macos_without_iterm_or_tty_reports_not_found()
    {
        var noTty = new FakeRunner((_, _) => FakeRunner.Ok("??"));
        var notThere = new FakeRunner((spec, _) => FakeRunner.Ok(spec.FileName == "/bin/ps" ? "ttys001" : "missing"));

        Assert.False(MacSessionFocus.Focus(1, noTty, _ => true));
        Assert.False(MacSessionFocus.Focus(1, notThere, _ => false));
        Assert.Equal(2, notThere.Calls.Count);
    }

    [Fact]
    public void Reads_the_parent_pid_even_when_the_command_name_has_spaces_and_parentheses()
    {
        Assert.Equal(812, LinuxSessionFocus.ParentFromStat("4242 (claude) S 812 4242 812 0 -1"));
        Assert.Equal(77, LinuxSessionFocus.ParentFromStat("90 (a (b) c) R 77 1 1"));
        Assert.Null(LinuxSessionFocus.ParentFromStat("garbage"));
    }

    [Fact]
    public void Lists_window_pids_from_hyprctl()
    {
        var pids = LinuxSessionFocus.WindowPids(
            """[{"pid":100,"class":"Alacritty"},{"pid":-1},{"class":"x"},{"pid":200}]""");

        Assert.Equal([100, 200], pids.Order());
        Assert.Empty(LinuxSessionFocus.WindowPids("not json"));
    }

    [Fact]
    public void Walks_up_to_the_terminal_that_owns_a_window()
    {
        var parents = new Dictionary<int, int> { [4242] = 4000, [4000] = 3000, [3000] = 1 };

        Assert.Equal(3000,
            LinuxSessionFocus.WindowOwner(4242, new HashSet<int> { 3000 }, pid => parents.GetValueOrDefault(pid)));
        Assert.Equal(4242, LinuxSessionFocus.WindowOwner(4242, new HashSet<int> { 4242 }, _ => null));
        Assert.Null(LinuxSessionFocus.WindowOwner(4242, new HashSet<int> { 9 }, pid => parents.GetValueOrDefault(pid)));
        Assert.Null(LinuxSessionFocus.WindowOwner(5, new HashSet<int> { 9 }, pid => pid)); // a loop ends
    }

    [Fact]
    public void Linux_focuses_the_owner_through_hyprctl()
    {
        var runner = new FakeRunner((spec, _) =>
            spec.Arguments[0] == "clients" ? FakeRunner.Ok("""[{"pid":3000}]""") : FakeRunner.Ok("ok"));

        Assert.True(LinuxSessionFocus.Focus(4242, runner, pid => pid == 4242 ? 3000 : null));
        Assert.Equal(["dispatch", "focuswindow", "pid:3000"], runner.Calls[1].Spec.Arguments);

        var noHyprland = new FakeRunner((_, _) => FakeRunner.Fail(127, "hyprctl: not found"));
        Assert.False(LinuxSessionFocus.Focus(4242, noHyprland, _ => null));
    }

    [Fact]
    public void Reading_a_parent_of_a_missing_process_is_null()
    {
        Assert.Null(LinuxSessionFocus.ReadParent(int.MaxValue - 1));
    }
}