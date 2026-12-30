using AgentsToolkit.Core.Services.ServerSetup.Steps;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class StepScriptsTests
{
    private const string Owner = "0123456789abcdef0123456789abcdef";
    private const string Token = "fedcba9876543210";

    [Fact]
    public void A_step_is_the_shebang_its_checked_parameters_the_library_then_its_file()
    {
        var script = StepScripts.Step(StepScripts.Packages, StepParameter.JobToken(Token));

        Assert.StartsWith("#!/bin/sh\njob_token='fedcba9876543210'\n" + ScriptSource.Text("lib"), script);
        Assert.EndsWith(ScriptSource.Text(StepScripts.Packages), script);
        Assert.DoesNotContain('\r', script);
    }

    [Fact]
    public void Every_step_and_the_helper_are_embedded()
    {
        foreach (var name in new[]
                 {
                     "wrapper", "upload", "lib", "agents-toolkit-remote", StepScripts.Probe, StepScripts.RootCheck,
                     StepScripts.Prepare, StepScripts.Packages, StepScripts.ServiceUser, StepScripts.Linger,
                     StepScripts.InstallHelper, StepScripts.Agent
                 })
            Assert.NotEmpty(ScriptSource.Text(name));
    }

    [Fact]
    public void The_installed_helper_carries_the_library_and_no_arguments()
    {
        var helper = StepScripts.InstalledHelper();

        Assert.StartsWith("#!/bin/sh\n", helper);
        Assert.Contains(ScriptSource.Text("lib"), helper);
        Assert.DoesNotContain("# @lib", helper);
        Assert.DoesNotContain("# @args", helper);
        Assert.DoesNotContain("set --", helper);
    }

    [Fact]
    public void A_helper_run_sets_its_arguments_only_when_it_is_not_its_own_job()
    {
        var run = StepScripts.HelperRun("clean", Token, "sign-ins", "projects");

        // The job a run starts is a copy of this text and gets --job: it must not be turned into a second run.
        Assert.Contains("[ \"${1:-}\" = --job ] || set -- 'clean' 'fedcba9876543210' 'sign-ins' 'projects'\n", run);
        Assert.Contains(ScriptSource.Text("lib"), run);
    }

    [Theory]
    [InlineData("clean; rm -rf /")]
    [InlineData("--job")]
    [InlineData("0123")]
    [InlineData("CLEAN")]
    public void A_helper_run_takes_only_its_verbs_tokens_and_data_kinds(string word)
    {
        Assert.Throws<ArgumentException>(() => StepScripts.HelperRun("clean", word));
    }

    [Fact]
    public void The_helper_s_install_step_carries_the_installed_helper_after_its_marker()
    {
        var step = StepScripts.InstallHelperStep(Owner);
        var marker = "# ==== the helper follows ====\n";

        Assert.StartsWith("#!/bin/sh\nowner='" + Owner + "'\nagents_sudo='no'\n", step);
        Assert.EndsWith(marker + StepScripts.InstalledHelper(), step);
        Assert.StartsWith("#!/bin/sh\nowner='" + Owner + "'\nagents_sudo='yes'\n",
            StepScripts.InstallHelperStep(Owner, true));
    }

    [Fact]
    public void The_installed_helper_takes_the_agents_packages_by_name_without_a_token()
    {
        var helper = StepScripts.InstalledHelper();

        Assert.Contains("agents-toolkit-remote packages <name>...", helper);
        Assert.Contains("grep -Eq '^[a-z0-9][a-z0-9+.-]{0,99}$'", helper);
    }
}
