using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Machines;

public class CleanMachineViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);
    private readonly FakeMachineActions _actions = new();

    [Fact]
    public void Every_kind_of_data_is_ticked_and_the_button_names_the_server()
    {
        var clean = new CleanMachineViewModel(_actions, En, "build box", "build-box", null);

        Assert.True(clean.SignIns && clean.Transcripts && clean.Projects);
        Assert.True(clean.RemovesAccount);
        Assert.False(clean.KeepsSome);
        Assert.Equal("Clean build box", clean.ButtonText);
        Assert.Contains("build box", clean.Intro, StringComparison.Ordinal);
    }

    [Fact]
    public void Unticking_says_what_stays_and_the_clean_sends_what_is_ticked()
    {
        var clean = new CleanMachineViewModel(_actions, En, "build box", "build-box", null);
        clean.ToggleSignInsCommand.Execute(null);

        Assert.True(clean.KeepsSome);
        clean.CleanCommand.Execute(null);

        Assert.Equal(("build-box", (string?)null, new CleanData(false, true, true)), _actions.Cleans.Single());
        Assert.False(clean.IsChoosing);
        Assert.Equal("build box is clean. The tray has forgotten it.", clean.ResultText);
    }

    [Fact]
    public void Packages_kept_for_something_else_are_named()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var clean = new CleanMachineViewModel(_actions, En, "build box", null, "session-1");
        var cleaned = 0;
        clean.Cleaned += (_, _) => cleaned++;

        clean.CleanCommand.Execute(null);
        Assert.True(clean.Run.IsRunning);
        _actions.Run.SetResult(new MachineRunOutcome { KeptPackages = ["git", "curl"] });

        Assert.Equal("Kept, because something else needs them: git, curl", clean.KeptText);
        Assert.Equal(En.CleanDoneContinue, clean.ResultText);
        Assert.Equal(1, cleaned);
    }

    [Fact]
    public void A_failed_clean_is_told_and_raises_no_cleaned()
    {
        _actions.Run = new TaskCompletionSource<MachineRunOutcome>();
        var clean = new CleanMachineViewModel(_actions, En, "build box", "build-box", null);
        var cleaned = false;
        clean.Cleaned += (_, _) => cleaned = true;

        clean.CleanCommand.Execute(null);
        _actions.Run.SetResult(MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.HelperRefused, "sudo: a password is required")));

        Assert.False(cleaned);
        Assert.Equal(En.FailHelperRefused, clean.Run.FailureTitle);
        Assert.Equal("", clean.ResultText);
    }
}
