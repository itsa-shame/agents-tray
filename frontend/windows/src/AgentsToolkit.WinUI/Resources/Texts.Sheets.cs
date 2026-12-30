namespace AgentsToolkit.WinUI.Resources;

/// <summary>
///     The texts of the sheets over the settings window (docs/settings-sheets/PLAN.md): the steps several sheets share,
///     their busy lines, and the sheets of the Subscriptions page. A sheet's own steps are with its feature's texts.
/// </summary>
public sealed partial class Texts
{
    public string SheetStepChoose => Get();
    public string SheetStepReview => Get();
    public string SheetStepDone => Get();
    public string SheetStepTarget => Get();
    public string SheetReading => Get();
    public string SheetWorking => Get();
    public string SubscriptionSheetTitle => Get();
    public string EditSubscription => Get();
}
