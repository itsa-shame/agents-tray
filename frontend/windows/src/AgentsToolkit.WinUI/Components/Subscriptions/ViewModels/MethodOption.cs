using System.Windows.Input;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

/// <summary>A method the Install step offers to install the agent with; the first one is the agent's own installer.</summary>
public sealed record MethodOption(InstallMethod Method, string Text, bool IsChecked, ICommand Choose)
{
    /// <summary>The control id: <c>add-subscription-method:Native</c>.</summary>
    public string Id => "add-subscription-method:" + Method;
}
