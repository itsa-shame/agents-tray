using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Domain.Tests.Machines;

public sealed class SetupValuesTests
{
    [Theory]
    [InlineData("add-1", true)]
    [InlineData("A_b-9", true)]
    [InlineData("", false)]
    [InlineData("a b", false)]
    [InlineData("run;id", false)]
    [InlineData(null, false)]
    public void A_run_id_is_letters_digits_underscores_and_dashes(string? id, bool valid)
    {
        Assert.Equal(valid, RunIds.IsRunId(id));
    }

    [Fact]
    public void A_run_id_is_at_most_64()
    {
        Assert.True(RunIds.IsRunId(new string('a', 64)));
        Assert.False(RunIds.IsRunId(new string('a', 65)));
    }

    [Fact]
    public void Only_every_kind_ticked_is_everything()
    {
        Assert.True(CleanData.Everything.IsEverything);
        Assert.False(new CleanData(true, true, false).IsEverything);
    }

    [Fact]
    public void A_run_succeeded_when_it_has_no_failure()
    {
        Assert.True(new MachineRunOutcome().Succeeded);
        Assert.False(MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.Cancelled, "")).Succeeded);
    }

    [Fact]
    public void A_setup_login_prints_everything_but_its_password()
    {
        var login = new SetupLogin("203.0.113.10", 22, "admin", SetupAuth.KeyFile)
            { IdentityFile = "/home/user/.ssh/id_ed25519", Password = "pa55word" };

        Assert.Equal("SetupLogin { Address = 203.0.113.10, Port = 22, User = admin, Auth = KeyFile, " +
                     "IdentityFile = /home/user/.ssh/id_ed25519, Password = (hidden) }", login.ToString());
        Assert.Contains("Password = none", (login with { Password = null }).ToString());
    }
}
