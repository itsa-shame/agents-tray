using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Tests.Launch;

/// <summary>What a call is let do by the token that came with it.</summary>
public sealed class AgentPermissionsTests
{
    private static readonly AgentTokens Tokens = new([
        new AgentToken("t1", "Ask me", new AgentSessions(true, false), ["main"]),
        new AgentToken("t2", "All", new AgentSessions(true, true, true), ["codex"])
    ]);

    private readonly AppConfig _config = AppConfig.Defaults("/home/user") with
    {
        AgentTokens = Tokens, AgentTokenSecrets = AgentTokenSecrets.None.For(Tokens)
    };

    [Fact]
    public void A_token_gives_its_own_rights_and_no_other_s()
    {
        var asks = AgentPermissions.OfToken(_config, _config.AgentTokenSecrets.Of("t1"));
        var all = AgentPermissions.OfToken(_config, _config.AgentTokenSecrets.Of("t2"));

        AgentPermissions.RequireOpen(asks, false);
        Assert.Contains("the prompt waits for the user", Refused(() => AgentPermissions.RequireOpen(asks, true)),
            StringComparison.Ordinal);
        Assert.Contains("without a terminal", Refused(() => AgentPermissions.RequireHeadless(asks)),
            StringComparison.Ordinal);
        AgentPermissions.RequireOpen(all, true);
        AgentPermissions.RequireHeadless(all);
    }

    [Fact]
    public void Without_a_token_or_with_a_deleted_one_nothing_is_allowed()
    {
        var deleted = _config.AgentTokenSecrets.Of("t1");
        var left = Tokens.Without("t1");
        var config = _config with { AgentTokens = left, AgentTokenSecrets = _config.AgentTokenSecrets.For(left) };

        Assert.Contains("has no token", Refused(() => AgentPermissions.OfToken(config, "")), StringComparison.Ordinal);
        Assert.Contains("deleted this agent's token", Refused(() => AgentPermissions.OfToken(config, deleted)),
            StringComparison.Ordinal);
    }

    private static string Refused(Action call)
    {
        var error = Assert.Throws<BackendException>(call);
        Assert.Equal(BackendErrorCode.Unsupported, error.Code);
        return error.Message;
    }
}
