using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Tests.Components.Settings;

/// <summary>
///     The settings' sheets over their editors (docs/settings-sheets/PLAN.md): the path of steps, the action on each
///     step with the id of the page button it replaces, and what Cancel takes back.
/// </summary>
public class SettingsSheetsTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly SeedItem Rules = new("claude-rules", "rules", true);

    private static readonly SyncReport SyncPreview = new([
        new SyncChange("claude-rules", "rules/sql.md", SyncChangeKind.Added)
    ], null) { Items = [Rules] };

    private static readonly TransferReport TransferPreview = new(
    [
        new TransferChange(TransferKind.Skills, "deploy", SyncChangeKind.Replaced, "main")
    ], null);

    [Fact]
    public void A_sheet_closes_once_and_says_so()
    {
        var cancelled = 0;
        var sync = new SyncEditor(En, () => Task.CompletedTask, () => cancelled++);
        var sheet = new SyncSheetViewModel(sync, En);
        var closed = 0;
        sheet.Closed += (_, _) => closed++;

        sheet.CloseCommand.Execute(null);
        sheet.Close();

        Assert.Equal(1, closed);
        Assert.Equal(1, cancelled);
    }

    [Fact]
    public void The_sync_walks_Choose_Review_Done_and_runs_on_Review()
    {
        var applied = 0;
        var sync = new SyncEditor(En, () =>
        {
            applied++;
            return Task.CompletedTask;
        }, () => { });
        sync.Open(En, "From Main (master) into Team", "help");
        var sheet = new SyncSheetViewModel(sync, En);
        Assert.Equal(["Choose", "Review", "Done"], sheet.Steps.Select(step => step.Key));
        Assert.Equal("From Main (master) into Team", sheet.Title);
        Assert.False(sheet.CanPrimary);
        Assert.False(sheet.CanGoBack);

        sync.Show(SyncPreview);
        Assert.Equal("sheet-next", sheet.PrimaryId);
        Assert.True(sheet.CanPrimary);
        sheet.PrimaryCommand.Execute(null);

        Assert.True(sheet.IsReviewStep);
        Assert.Equal("sync-form-apply", sheet.PrimaryId);
        Assert.Equal(En.SyncApply, sheet.PrimaryText);
        Assert.True(sheet.CanGoBack);
        sheet.BackCommand.Execute(null);
        Assert.True(sheet.IsChooseStep);
        sheet.PrimaryCommand.Execute(null);
        Assert.True(sheet.IsReviewStep);
        sheet.PrimaryCommand.Execute(null);

        Assert.True(sheet.IsDoneStep);
        Assert.Equal(1, applied);
        Assert.Null(sheet.PrimaryText);
    }

    [Fact]
    public void The_sync_waits_for_a_tick_before_Review()
    {
        var sync = new SyncEditor(En, () => Task.CompletedTask, () => { });
        sync.Open(En, "title", "help");
        var sheet = new SyncSheetViewModel(sync, En);
        sync.Show(SyncPreview);

        sync.Choices[0].ToggleCommand.Execute(null);

        Assert.False(sheet.CanPrimary);
    }

    [Fact]
    public void The_copy_walks_Target_Choose_Review_Done()
    {
        var chosen = new List<string>();
        var transfer = new TransferEditor(En, () => Task.CompletedTask, () => { }, chosen.Add);
        transfer.Open(En, "From Main to a subscription of another agent", [new SelectOption("work", "Work (Codex)")]);
        var sheet = new TransferSheetViewModel(transfer, En);
        Assert.Equal(["Target", "Choose", "Review", "Done"], sheet.Steps.Select(step => step.Key));
        Assert.False(sheet.CanPrimary);

        transfer.Aim("work", "help", kind => kind.ToString());
        Assert.True(sheet.CanPrimary);
        sheet.PrimaryCommand.Execute(null);
        Assert.True(sheet.IsChooseStep);
        transfer.Busy = true;
        Assert.False(sheet.CanPrimary);
        Assert.Equal(En.SheetReading, sheet.BusyText);
        transfer.Show(TransferPreview, change => [change.Name]);
        transfer.Busy = false;
        Assert.True(sheet.CanPrimary);

        sheet.PrimaryCommand.Execute(null);
        Assert.True(sheet.IsResultStep);
        Assert.Equal("transfer-form-apply", sheet.PrimaryId);
        Assert.True(sheet.CanPrimary);
        sheet.BackCommand.Execute(null);
        Assert.True(sheet.IsChooseStep);
    }

    [Fact]
    public void A_new_configuration_walks_its_steps_and_Cancel_takes_the_draft_back()
    {
        var starts = new List<string>();
        var restored = 0;
        var name = "Configuration 1";
        var sheet = new ConfigurationSheetViewModel(En,
            [new SelectOption("\u0001empty", "Empty configuration"), new SelectOption("plan", "Plan  ·  --permission-mode plan")],
            "\u0001empty", starts.Add, () => restored++, () => name);

        Assert.True(sheet.IsNew);
        Assert.Equal(["config-start:empty", "config-start:plan"], sheet.StartRows.Select(row => row.Id));
        Assert.True(sheet.StartRows[0].IsChecked);
        Assert.Null(sheet.Steps[1].Go);
        sheet.StartRows[1].Choose.Execute("plan");
        Assert.Equal(["plan"], starts);
        Assert.True(sheet.StartRows[1].IsChecked);

        name = " ";
        sheet.Refresh();
        Assert.False(sheet.CanPrimary);
        name = "Plan";
        sheet.Refresh();
        for (var step = 0; step < 3; step++) sheet.PrimaryCommand.Execute(null);

        Assert.True(sheet.IsCheckStep);
        Assert.Equal("config-done", sheet.PrimaryId);
        Assert.Equal(En.ConfigAdd, sheet.PrimaryText);
        Assert.True(sheet.CanPrimary);

        sheet.CloseCommand.Execute(null);
        Assert.Equal(1, restored);
    }

    [Fact]
    public void An_edited_configuration_can_jump_to_a_step_and_Done_keeps_the_draft()
    {
        var restored = 0;
        var sheet = new ConfigurationSheetViewModel(En, [], null, _ => { }, () => restored++, () => "Review");

        Assert.False(sheet.IsNew);
        Assert.Equal(Texts.Fill(En.EditConfigurationTitle, "Review"), sheet.Title);
        Assert.Equal(En.ConfigStepName, sheet.Steps[0].Name);
        sheet.Steps[3].Go!.Execute("Check");
        Assert.True(sheet.IsCheckStep);
        Assert.Equal(En.ConfigDone, sheet.PrimaryText);

        sheet.PrimaryCommand.Execute(null);
        Assert.Equal(0, restored);
    }

    [Fact]
    public void An_install_sheet_runs_once_then_waits_for_the_scan()
    {
        var runs = 0;
        string? found = null;
        var sheet = new VersionsSheetViewModel(VersionsSheetKind.Install, En, t => Texts.Fill(t.InstallSheetTitle, "Codex"),
            () => true, () =>
            {
                runs++;
                return () => found;
            });
        Assert.Equal("versions-install-run", sheet.PrimaryId);
        Assert.Equal(En.VersionsInstallRun, sheet.PrimaryText);
        Assert.Equal(En.Cancel, sheet.CloseText);

        sheet.PrimaryCommand.Execute(null);
        Assert.Equal(1, runs);
        Assert.True(sheet.IsRunStep);
        Assert.Null(sheet.PrimaryText);
        Assert.Equal(En.VersionsWaitInstall, sheet.BusyText);
        Assert.Equal(En.Close, sheet.CloseText);

        found = "Codex 0.172.0 is installed.";
        sheet.Refresh();
        Assert.Equal(found, sheet.DoneText);
        Assert.Null(sheet.BusyText);
    }

    [Fact]
    public void An_uninstall_sheet_is_the_question_and_cannot_run_while_its_plan_says_no()
    {
        var sheet = new VersionsSheetViewModel(VersionsSheetKind.Uninstall, En, t => Texts.Fill(t.UninstallTitle, "Claude"),
            () => false, () => () => null, "Claude at C:\\Users\\user\\.local\\bin\\claude.exe is removed in a terminal.");

        Assert.Equal("Uninstall Claude?", sheet.Title);
        Assert.Equal(["Check", "Uninstall"], sheet.Steps.Select(step => step.Key));
        Assert.True(sheet.HasSubject);
        Assert.Equal(En.UninstallConfirm, sheet.PrimaryText);
        Assert.False(sheet.CanPrimary);
    }

    [Fact]
    public async Task A_subscription_sheet_saves_only_what_changed_and_keeps_a_refusal_open()
    {
        var saves = new List<(string? Name, bool? Memory)>();
        string? refusal = "That name is taken";
        var cancelled = 0;
        var tile = Tile();
        var sheet = new SubscriptionSheetViewModel(tile, En, (name, memory) =>
        {
            saves.Add((name, memory));
            return Task.FromResult<string?>(refusal);
        }, () => cancelled++, connected => connected ? "on" : "off");
        var closed = false;
        sheet.Closed += (_, _) => closed = true;

        Assert.Equal("subscription-save", sheet.PrimaryId);
        Assert.True(sheet.IsLocal);
        Assert.Equal("on", sheet.MemoryHelp);
        sheet.Name = "Team";
        sheet.ToggleMemoryCommand.Execute(null);
        Assert.Equal("off", sheet.MemoryHelp);
        sheet.PrimaryCommand.Execute(null);
        await Task.Yield();

        Assert.Equal(("Team", (bool?)false), saves.Single());
        Assert.Equal(refusal, sheet.Error);
        Assert.False(closed);

        refusal = null;
        sheet.Name = "Work";
        sheet.ToggleMemoryCommand.Execute(null);
        sheet.PrimaryCommand.Execute(null);
        await Task.Yield();

        Assert.Equal((null, null), saves[1]);
        Assert.True(closed);
        Assert.Equal(0, cancelled);
    }

    [Fact]
    public void Cancel_in_a_subscription_sheet_takes_its_browser_profile_back()
    {
        var cancelled = 0;
        var sheet = new SubscriptionSheetViewModel(Tile(), En, (_, _) => Task.FromResult<string?>(null),
            () => cancelled++, _ => "");

        sheet.CloseCommand.Execute(null);

        Assert.Equal(1, cancelled);
    }

    private static AccountRow Tile()
    {
        return new AccountRow("work", "Work", "Max", false, true, ValueList<LimitRow>.Empty, null, "")
        {
            Agent = AgentKind.Claude,
            SharedMemory = true
        };
    }
}
