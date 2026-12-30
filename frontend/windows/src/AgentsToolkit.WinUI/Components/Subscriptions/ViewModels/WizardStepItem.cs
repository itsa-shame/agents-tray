using System.Globalization;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>A step in the Add subscription window's header: its place on the path and name, the current one strong.</summary>
public sealed record WizardStepItem(AddSubscriptionStep Step, int Position, string Name, bool IsCurrent, bool IsDone)
{
    public string Number => Position.ToString(CultureInfo.InvariantCulture);

    public bool IsAhead => !IsCurrent && !IsDone;

    /// <summary>The control id: <c>add-subscription-step:Machine</c> (docs/testing/harness/ui-ids.md).</summary>
    public string Id => "add-subscription-step:" + Step;
}
