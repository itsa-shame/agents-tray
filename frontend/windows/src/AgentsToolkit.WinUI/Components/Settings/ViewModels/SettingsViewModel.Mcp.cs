using System.Windows.Input;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Common.Mvvm;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>Agents › MCP server: what agents may do with other agents through the tray's own MCP server.</summary>
public sealed partial class SettingsViewModel
{
    private ICommand? _toggleOpenSessions;
    private ICommand? _toggleRunHeadless;

    /// <summary>Agents may open sessions of other agents (docs/open-session/PLAN.md); off until ticked.</summary>
    public bool AgentsOpenSessions => ShownAgentSessions.Open;

    /// <summary>Agents may run other agents without a terminal; off until ticked.</summary>
    public bool AgentsRunHeadless => ShownAgentSessions.Headless;

    public ICommand ToggleAgentsOpenSessionsCommand => _toggleOpenSessions ??= new RelayCommand(() =>
    {
        var shown = ShownAgentSessions;
        Change(draft => draft with { AgentSessions = shown with { Open = !shown.Open } });
    });

    public ICommand ToggleAgentsRunHeadlessCommand => _toggleRunHeadless ??= new RelayCommand(() =>
    {
        var shown = ShownAgentSessions;
        Change(draft => draft with { AgentSessions = shown with { Headless = !shown.Headless } });
    });

    private AgentSessions ShownAgentSessions => _draft.AgentSessions ?? _config?.AgentSessions ?? AgentSessions.None;

    private void ShowMcp()
    {
        Raise(nameof(AgentsOpenSessions));
        Raise(nameof(AgentsRunHeadless));
    }
}
