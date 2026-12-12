using AgentsTray.Core.Services.ServerSetup.Steps;

namespace AgentsTray.Core.Tests.Services.ServerSetup;

public sealed class StepOutputTests
{
    [Fact]
    public void The_tray_s_lines_are_marks_and_the_rest_is_the_step_s_own_output()
    {
        var output = StepOutput.Of([
            "agents-tray-elevation: sudo-password", "agents-tray-step: start", "Reading package lists...",
            "agents-tray-fact: os-id=debian", "agents-tray-fact: os-name=Debian GNU/Linux 12 (bookworm)",
            "agents-tray: a sentence for people", "agents-tray-kept: libssl3 sudo"
        ]);

        Assert.True(output.Started);
        Assert.Equal("sudo-password", output.First(StepOutput.Elevation));
        Assert.Equal(["Reading package lists...", "agents-tray: a sentence for people"], output.Text);
        Assert.Equal("Debian GNU/Linux 12 (bookworm)", output.Facts()["os-name"]);
        Assert.Equal(["libssl3 sudo"], output.All(StepOutput.Kept));
    }

    [Fact]
    public void A_step_that_never_marked_its_start_did_not_run()
    {
        Assert.False(StepOutput.Of(["agents-tray-elevation: sudo-password"]).Started);
    }

    [Fact]
    public void The_first_fact_of_a_name_counts()
    {
        var output = StepOutput.Of(["agents-tray-fact: sudo=yes", "agents-tray-fact: sudo=no", "agents-tray-fact: broken"]);

        Assert.Equal("yes", output.Facts()["sudo"]);
        Assert.Single(output.Facts());
    }
}
