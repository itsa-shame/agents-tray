using AgentsToolkit.Sandbox.Services.ServerSetup;

namespace AgentsToolkit.Sandbox.Tests.Services.ServerSetup;

/// <summary>What a call of the root helper is recorded with: the specs read which data kinds a clean was sent.</summary>
public class HelperStepsTests
{
    [Fact]
    public void A_cleans_call_names_its_data_kinds_and_leaves_its_token_out()
    {
        var call = HelperSteps.Call(["clean", "0a1b2c3d4e5f", "sign-ins", "transcripts"]);

        Assert.Equal("clean", call["words"]!.GetValue<string>());
        Assert.Equal(["sign-ins", "transcripts"], call["kinds"]!.AsArray().Select(kind => kind!.GetValue<string>()));
        Assert.DoesNotContain("0a1b2c3d4e5f", call.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_clean_that_keeps_every_kind_names_none_and_an_update_names_no_kinds()
    {
        var keepAll = HelperSteps.Call(["clean", "token"]);
        var update = HelperSteps.Call(["update", "token"]);

        Assert.Empty(keepAll["kinds"]!.AsArray());
        Assert.Equal("update", update["words"]!.GetValue<string>());
        Assert.False(update.ContainsKey("kinds"));
    }
}
