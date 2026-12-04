using AgentsTray.Core.Services.Settings.Helpers;
using AgentsTray.Core.Services.Settings.Models;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Tests.Services.Settings;

[Trait("Paths", "Windows")]
public class VersionChoicesTests
{
    private const string Native = @"C:\Users\user\.local\bin\claude.exe";
    private const string Npm = @"C:\Users\user\AppData\Roaming\npm\claude.cmd";

    private static readonly AppConfig Saved =
        new AppConfig(Language.En, @"C:\Users\user", TerminalTarget.NewWindow) with
        {
            Versions = AgentVersionPrefs.None.With(AgentKind.Claude, new AgentVersionPref(Native, "2.1.330"))
        };

    [Fact]
    public void A_chosen_install_is_saved_with_the_pinned_version_kept()
    {
        var draft = SettingsDraft.None with { Versions = VersionChoices.None.WithInstall(AgentKind.Claude, Npm) };

        var config = draft.Against(Saved, null).ApplyTo(Saved);

        Assert.Equal(new AgentVersionPref(Npm, "2.1.330"), config.Versions.For(AgentKind.Claude));
    }

    [Fact]
    public void Choosing_the_saved_install_again_is_no_change_but_a_freeze_stays()
    {
        var draft = SettingsDraft.None with
        {
            Versions = VersionChoices.None.WithInstall(AgentKind.Claude, Native).WithFreeze(AgentKind.Codex, true)
        };

        var against = draft.Against(Saved, null);

        Assert.Equal(VersionChoices.None.WithFreeze(AgentKind.Codex, true), against.Versions);
        Assert.True((draft with { Versions = VersionChoices.None.WithInstall(AgentKind.Claude, Native) })
            .Against(Saved, null).IsEmpty);
    }

    [Fact]
    public void Choices_compare_by_value_and_can_be_taken_back()
    {
        var one = VersionChoices.None.WithFreeze(AgentKind.Antigravity, false).WithInstall(AgentKind.Codex, Npm);
        var same = VersionChoices.None.WithInstall(AgentKind.Codex, Npm).WithFreeze(AgentKind.Antigravity, false);

        Assert.Equal(one, same);
        Assert.Equal(VersionChoices.None, one.WithoutInstall(AgentKind.Codex).WithoutFreeze(AgentKind.Antigravity));
        Assert.True(VersionChoices.None.IsEmpty);
        Assert.Equal(false, one.FreezeOf(AgentKind.Antigravity));
        Assert.Null(one.FreezeOf(AgentKind.Claude));
        Assert.Equal(Npm, one.InstallOf(AgentKind.Codex));
    }
}