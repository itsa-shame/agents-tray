using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>
///     A machine the Machine step offers: this computer, a stored server, or a new server; a server that is not
///     connected cannot be chosen and says why.
/// </summary>
/// <param name="Value">The machine's id (<c>local</c> for this computer), or <see cref="NewServer" />.</param>
/// <param name="Detail">Under the name: whether the agent is there, why the server cannot be chosen, what a new one gets.</param>
public sealed record MachineOption(string Value, string Text, string Detail, bool IsChecked, bool IsEnabled, ICommand Choose)
{
    /// <summary>The value of "A new server…": never a machine's id (an id has no "+").</summary>
    public const string NewServer = "+new";

    /// <summary>The control id: <c>add-subscription-machine:&lt;id&gt;</c>, or <c>add-subscription-new-server</c>.</summary>
    public string Id => Value == NewServer ? "add-subscription-new-server" : "add-subscription-machine:" + Value;
}
