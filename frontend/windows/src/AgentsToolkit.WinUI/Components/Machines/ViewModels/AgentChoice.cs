using System.Windows.Input;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>An agent the Add machine window can install on the server: a check box.</summary>
public sealed record AgentChoice(AgentKind Agent, string Name, bool IsChecked, ICommand Toggle)
{
    public string Id => "add-machine-agent:" + Agent;

    /// <summary>The agent another flow needs (Add subscription's): ticked and not to be unticked.</summary>
    public bool IsLocked { get; init; }

    public bool IsEnabled => !IsLocked;
}
