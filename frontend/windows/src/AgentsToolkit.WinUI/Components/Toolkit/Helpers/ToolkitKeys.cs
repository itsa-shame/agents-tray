using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.WinUI.Components.Toolkit.Helpers;

/// <summary>An entry's key as the backend writes it: <c>kind/name</c> (<c>skills/review</c>, <c>servers/docs</c>).</summary>
public static class ToolkitKeys
{
    public static string Of(ToolkitKind kind, string name)
    {
        return $"{Code(kind)}/{name}";
    }

    public static string Code(ToolkitKind kind)
    {
        return kind switch
        {
            ToolkitKind.Skills => "skills",
            ToolkitKind.Rules => "rules",
            ToolkitKind.Agents => "agents",
            _ => "servers"
        };
    }
}
