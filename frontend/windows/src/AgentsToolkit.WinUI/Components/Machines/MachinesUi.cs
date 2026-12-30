using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Design;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines;

/// <summary>The machines' views' x:Bind functions: texts picked by state and enum names as command parameters.</summary>
public static class MachinesUi
{
    /// <summary>An agent's name as a command's parameter (a boxed .NET enum cannot reach a WinRT property under NativeAOT).</summary>
    public static string AgentName(AgentKind agent)
    {
        return agent.ToString();
    }

    /// <summary>The host key step's button: "Trust and continue", or "Next" for a key trusted already.</summary>
    public static string TrustText(Texts texts, bool trusted)
    {
        return trusted ? texts.Next : texts.TrustHostKey;
    }

    /// <summary>The window's last button: Close once the server is set up, else Cancel.</summary>
    public static string CloseText(Texts texts, bool succeeded)
    {
        return succeeded ? texts.Close : texts.Cancel;
    }

    /// <summary>The Clean window's button: Cancel before the clean starts, Close afterwards.</summary>
    public static string CleanCloseText(Texts texts, bool choosing)
    {
        return choosing ? texts.Cancel : texts.Close;
    }

    /// <summary>A machine's mark in the table: a window for this computer, a server's units for a server.</summary>
    public static string MachineIcon(string id)
    {
        return MachineIds.IsLocal(id) ? Icons.Window : Icons.Server;
    }

    /// <summary>Update stands out (the accent) while the server part needs it.</summary>
    public static ButtonKind UpdateKind(bool needed)
    {
        return needed ? ButtonKind.Accent : ButtonKind.Standard;
    }
}
