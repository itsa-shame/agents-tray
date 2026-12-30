namespace AgentsToolkit.UI.Components.Menus;

/// <summary>A page that shows the app's own menus over its content (the card, the history window).</summary>
public interface IMenuHost
{
    MenuLayer Menus { get; }
}