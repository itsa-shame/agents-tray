using System.Text.Json;
using AgentsToolkit.TestEngine.Channel;
using AgentsToolkit.TestEngine.Commands.Models;
using AgentsToolkit.TestEngine.Services.Models;

namespace AgentsToolkit.TestEngine.Tests.Commands.Models;

public class WaitConditionTests
{
    private static readonly IReadOnlyDictionary<string, object?> Row = new Dictionary<string, object?>
    {
        ["text"] = null,
        ["texts"] = new List<string> { "Explaining the build", "80k of 200k · idle · home" },
        ["model"] = new Dictionary<string, object?>
        {
            ["Row.Working"] = false, ["Row.Percent"] = 40.0, ["Row.PercentText"] = "40%", ["Row.Agent"] = "Claude"
        }
    };

    [Fact]
    public void Values_are_found_through_nested_maps_and_dotted_keys()
    {
        var condition = Condition("""{"match":{"model.Row.Working":false,"model.Row.Percent":40,"model.Row.PercentText":"40%"}}""");

        Assert.True(condition.ValuesMatch(Row));
        Assert.False(Condition("""{"match":{"model.Row.Working":true}}""").ValuesMatch(Row));
        Assert.False(Condition("""{"match":{"model.Row.Missing":null}}""").ValuesMatch(Row));
        Assert.False(Condition("""{"match":{"model.Row.Working":false}}""").ValuesMatch(null));
    }

    [Fact]
    public void Texts_match_exactly_or_in_part()
    {
        Assert.True(Condition("""{"text":"Explaining the build"}""").TextMatches(Row));
        Assert.True(Condition("""{"contains":"80k of 200k"}""").TextMatches(Row));
        Assert.False(Condition("""{"text":"Explaining"}""").TextMatches(Row));
        Assert.True(Condition("""{}""").TextMatches(null));
    }

    [Fact]
    public void A_condition_reads_its_state_and_describes_itself()
    {
        var condition = Condition("""{"state":"visible","contains":"idle","match":{"model.Row.Working":false}}""");

        Assert.Equal("visible", condition.State);
        Assert.Equal("visible containing 'idle' matching model.Row.Working=false", condition.Describe());
        Assert.Equal("attached", Condition("{}").State);
        Assert.Equal(RpcErrorCodes.InvalidParams,
            Assert.Throws<EngineException>(() => Condition("""{"state":"gone"}""")).Code);
        Assert.Equal(RpcErrorCodes.InvalidParams,
            Assert.Throws<EngineException>(() => Condition("""{"match":[1]}""")).Code);
    }

    private static WaitCondition Condition(string json)
    {
        return WaitCondition.From(new RpcParams(JsonDocument.Parse(json).RootElement.Clone()));
    }
}
