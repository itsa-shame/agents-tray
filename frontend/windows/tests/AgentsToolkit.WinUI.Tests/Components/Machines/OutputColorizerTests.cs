using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Machines.Models;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

public class OutputColorizerTests
{
    private static OutputKind[] KindsOf(params string[] lines)
    {
        var colorizer = new OutputColorizer();
        return lines.Select(line => colorizer.Next(line).First(span => span.Kind != OutputKind.Link).Kind).ToArray();
    }

    [Fact]
    public void Apt_errors_carry_the_indented_lines_under_them_until_the_next_line_of_its_own()
    {
        var kinds = KindsOf(
            "Err:5 http://archive.example/ubuntu noble/universe amd64 Packages",
            "  Hash Sum mismatch",
            "   - SHA256:ce57756edcce0a5f7993ceb89057e1510148e04e3b85a066d780e4bc00485c8a",
            "Get:7 http://archive.example/ubuntu noble-security/multiverse amd64 Packages [68.4 kB]",
            "E: Unable to fetch some archives, maybe run apt-get update or try with --fix-missing?",
            "The following NEW packages will be installed:",
            "  tmux git");

        Assert.Equal(
            [
                OutputKind.Error, OutputKind.Error, OutputKind.Error, OutputKind.Quiet, OutputKind.Error,
                OutputKind.Plain, OutputKind.Plain
            ],
            kinds);
    }

    [Theory]
    [InlineData("W: Some index files failed to download.", OutputKind.Warning)]
    [InlineData("apt-get failed (attempt 1); fetching the lists again", OutputKind.Warning)]
    [InlineData("warning: setlocale: LC_ALL: cannot change locale", OutputKind.Warning)]
    [InlineData("error: could not lock config file", OutputKind.Error)]
    [InlineData("curl: (6) Could not resolve host: example.invalid", OutputKind.Error)]
    [InlineData("installed: tmux git bubblewrap ca-certificates curl", OutputKind.Success)]
    [InlineData("done.", OutputKind.Success)]
    [InlineData("✔ Claude Code successfully installed!", OutputKind.Success)]
    [InlineData("Setting up tmux (3.4-1ubuntu0.1) ...", OutputKind.Quiet)]
    [InlineData("Reading package lists...", OutputKind.Quiet)]
    [InlineData("installing: tmux git", OutputKind.Plain)]
    [InlineData("", OutputKind.Plain)]
    public void A_line_is_coloured_by_what_it_says(string line, OutputKind kind)
    {
        Assert.Equal(kind, OutputColorizer.KindOf(line));
    }

    [Fact]
    public void Addresses_are_links_inside_the_line_but_not_in_faint_progress()
    {
        var colorizer = new OutputColorizer();

        var failed = colorizer.Next("E: Failed to fetch http://archive.example/pool/perl.deb  Hash Sum mismatch");
        var fetched = colorizer.Next("Get:1 http://archive.example/ubuntu noble InRelease [256 kB]");

        Assert.Equal(
            [
                new OutputSpan("E: Failed to fetch ", OutputKind.Error),
                new OutputSpan("http://archive.example/pool/perl.deb", OutputKind.Link),
                new OutputSpan("  Hash Sum mismatch", OutputKind.Error)
            ],
            failed);
        Assert.Equal([new OutputSpan("Get:1 http://archive.example/ubuntu noble InRelease [256 kB]", OutputKind.Quiet)], fetched);
    }

    [Fact]
    public void Reset_forgets_the_error_above()
    {
        var colorizer = new OutputColorizer();
        colorizer.Next("E: Unable to fetch some archives");

        colorizer.Reset();

        Assert.Equal(OutputKind.Plain, colorizer.Next("  tmux").Single().Kind);
    }
}
