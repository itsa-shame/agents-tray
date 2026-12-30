using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Mcp.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Mcp.Helpers;

/// <summary>What Settings › Agents › MCP server shows of the tokens (docs/mcp-tokens/PLAN.md).</summary>
public static class TokensPage
{
    public static IReadOnlyList<TokenRow> Rows(AgentTokens tokens, string? selected, IReadOnlyList<AccountRow> tiles,
        Texts t, ICommand select, ICommand edit)
    {
        return tokens.Items.Select(token => new TokenRow(token.Id, token.Name, Rights(token.Allowed, t),
            SubscriptionsOf(token, tiles, t), token.Id == selected, select, edit)).ToList();
    }

    /// <summary>"open and send; run without a terminal".</summary>
    public static string Rights(AgentSessions allowed, Texts t)
    {
        string[] open = allowed.Open ? [allowed.Send ? t.TokenAllowsSend : t.TokenAllowsOpen] : [];
        string[] headless = allowed.Headless ? [t.TokenAllowsHeadless] : [];
        return string.Join("; ", [.. open, .. headless]);
    }

    /// <summary>The subscriptions a token can be given: this computer's.</summary>
    public static IReadOnlyList<AccountRow> Local(IReadOnlyList<AccountRow> tiles)
    {
        return tiles.Where(tile => tile.IsLocal).ToList();
    }

    public static string NameOf(AccountRow tile)
    {
        return $"{AgentKinds.DisplayName(tile.Agent)} · {tile.Name}";
    }

    /// <summary>A token to start from: the first free "Token n", which may open sessions and brings the skill.</summary>
    public static AgentToken New(AgentTokens tokens, Texts t)
    {
        var name = Enumerable.Range(1, int.MaxValue - 1).Select(n => Texts.Fill(t.NewTokenName, n))
            .First(candidate => !IsTaken(tokens, "", candidate));
        return new AgentToken(AgentToken.NewId(), name, new AgentSessions(true, false), [], true);
    }

    /// <summary>Whether a token other than <paramref name="id" /> has the name.</summary>
    public static bool IsTaken(AgentTokens tokens, string id, string name)
    {
        return tokens.Items.Any(token =>
            token.Id != id && string.Equals(token.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static string SubscriptionsOf(AgentToken token, IReadOnlyList<AccountRow> tiles, Texts t)
    {
        var names = Local(tiles).Where(tile => token.Subscriptions.Contains(tile.Id, StringComparer.Ordinal))
            .Select(NameOf).ToList();
        return names.Count == 0 ? t.TokenNoSubscriptions : string.Join(", ", names);
    }
}
