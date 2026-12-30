using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

/// <summary>
///     What Settings › Agents › Configurations shows, laid out like Launch › Method: a select of the agent's
///     subscriptions ("All subscriptions" first: the agent's default), and one table whose radio marks the picked one's
///     configuration. A table of the subscriptions of its own under this one left the window with a few of them.
/// </summary>
public static class ConfigurationsPage
{
    /// <summary>The select's "All subscriptions": the table then sets the agent's default.</summary>
    public const string AllScope = "";

    /// <summary>The row of a subscription's table that follows the agent's default: no configuration's id.</summary>
    public const string InheritRowId = "\u0001inherit";

    /// <summary>
    ///     "All subscriptions", then the agent's subscriptions of this computer: a server's choose among the server's own
    ///     configurations (docs/remote-agents/PLAN.md, decision 4).
    /// </summary>
    public static IReadOnlyList<SelectOption> ScopeOptions(IReadOnlyList<AccountRow> tiles, AgentKind agent, Texts t)
    {
        return
        [
            new SelectOption(AllScope, t.MethodScopeAll),
            .. tiles.Where(tile => tile.Agent == agent && tile.IsLocal).Select(tile => new SelectOption(tile.Id, tile.Name))
        ];
    }

    /// <summary>
    ///     The table of <paramref name="scope" />: "No configuration" and the agent's configurations, the scope's choice
    ///     checked; for a subscription "Agent default (…)" first, checked while it has no choice of its own.
    /// </summary>
    public static IReadOnlyList<LaunchConfigRow> Rows(AgentKind agent, AgentLaunchConfigs configs, string scope,
        string? selectedId, Texts t, ICommand choose, ICommand select, ICommand edit)
    {
        var chosen = scope == AllScope
            ? configs.DefaultId
            : configs.ChoiceOf(scope) switch
            {
                null => InheritRowId,
                AgentLaunchConfigs.NoneChoice => null,
                var own => own
            };

        LaunchConfigRow Row(string? id, string name, string arguments)
        {
            return new LaunchConfigRow(id, name, arguments, id == chosen, id == selectedId, choose, select, edit);
        }

        var rows = configs.Items.Select(item =>
            Row(item.Id, item.Name, string.Join(' ', LaunchConfigRules.Arguments(agent, item))));
        return scope == AllScope
            ? [Row(null, t.NoConfiguration, ""), .. rows]
            : [Row(InheritRowId, t.AgentDefault(configs.Default?.Name), ""), Row(null, t.NoConfiguration, ""), .. rows];
    }

    /// <summary>A row's radio: the agent's default, or the picked subscription's own choice (its default row clears it).</summary>
    public static AgentLaunchConfigs Choose(AgentLaunchConfigs configs, string scope, string? id)
    {
        return scope == AllScope
            ? configs.WithDefault(id)
            : configs.WithSubscription(scope, id == InheritRowId ? null : id ?? AgentLaunchConfigs.NoneChoice);
    }
}
