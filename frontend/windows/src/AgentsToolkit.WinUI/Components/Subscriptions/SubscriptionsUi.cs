using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.WinUI.Components.Subscriptions;

/// <summary>The Add subscription window's x:Bind functions: enum names as command parameters.</summary>
public static class SubscriptionsUi
{
    /// <summary>A method's name as a command's parameter (a boxed .NET enum cannot reach a WinRT property under NativeAOT).</summary>
    public static string MethodName(InstallMethod method)
    {
        return method.ToString();
    }
}
