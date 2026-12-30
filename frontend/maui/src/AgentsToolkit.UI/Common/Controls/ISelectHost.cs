namespace AgentsToolkit.UI.Common.Controls;

/// <summary>What shows a <see cref="SelectBox" />'s options: the view the box sits in (SettingsView).</summary>
public interface ISelectHost
{
    void ShowOptions(SelectBox box);
}