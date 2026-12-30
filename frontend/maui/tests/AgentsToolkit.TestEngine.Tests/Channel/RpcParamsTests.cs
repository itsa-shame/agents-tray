using System.Text.Json;
using AgentsToolkit.TestEngine.Channel;
using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.TestEngine.Services.Ui.Models;

namespace AgentsToolkit.TestEngine.Tests.Channel;

public class RpcParamsTests
{
    [Fact]
    public void A_target_is_an_id_or_a_window_and_a_path()
    {
        var shortForm = Params("""{"target":"settings-ok"}""").Target();
        Assert.Null(shortForm.Window);
        Assert.Equal(["settings-ok"], shortForm.Path);
        Assert.Equal("settings-ok", UiTarget.Of("settings-ok").ToString());

        var target = Params("""{"target":{"window":"settings","path":["subscription:work","rename"]}}""").Target();
        Assert.Equal("settings", target.Window);
        Assert.Equal(["subscription:work", "rename"], target.Path);
        Assert.Equal("settings: subscription:work > rename", target.ToString());

        var byId = Params("""{"target":{"id":"settings-ok"}}""").Target();
        Assert.Null(byId.Window);
        Assert.Equal(["settings-ok"], byId.Path);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"target":5}""")]
    [InlineData("""{"target":{"path":[]}}""")]
    [InlineData("""{"target":{"path":["ok", " "]}}""")]
    [InlineData("""{"target":{"window":"settings"}}""")]
    public void A_bad_target_is_invalid_params(string json)
    {
        var error = Assert.Throws<EngineException>(() => Params(json).Target());
        Assert.Equal(RpcErrorCodes.InvalidParams, error.Code);
    }

    [Fact]
    public void Values_are_read_with_their_types_checked()
    {
        var p = Params("""{"text":"hi","taps":2,"submit":true,"path":["A","B"],"none":null}""");

        Assert.Equal("hi", p.String("text"));
        Assert.Equal(2, p.Int("taps", 1));
        Assert.Equal(1, p.Int("missing", 1));
        Assert.True(p.OptionalBool("submit"));
        Assert.Null(p.OptionalBool("none"));
        Assert.Null(p.OptionalString("none"));
        Assert.Equal(["A", "B"], p.Strings("path"));
        Assert.Equal(RpcErrorCodes.InvalidParams, Assert.Throws<EngineException>(() => p.Int("text", 0)).Code);
        Assert.Equal(RpcErrorCodes.InvalidParams, Assert.Throws<EngineException>(() => p.String("missing")).Code);
        Assert.Equal(RpcErrorCodes.InvalidParams, Assert.Throws<EngineException>(() => p.OptionalBool("taps")).Code);
    }

    private static RpcParams Params(string json)
    {
        return new RpcParams(JsonDocument.Parse(json).RootElement.Clone());
    }
}
