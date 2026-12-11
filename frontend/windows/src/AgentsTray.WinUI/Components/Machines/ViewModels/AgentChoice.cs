using System.Windows.Input;
using AgentsTray.Domain.Agents;

namespace AgentsTray.WinUI.Components.Machines.ViewModels;

/// <summary>An agent the Add machine window can install on the server: a check box.</summary>
public sealed record AgentChoice(AgentKind Agent, string Name, bool IsChecked, ICommand Toggle)
{
    public string Id => "add-machine-agent:" + Agent;
}
