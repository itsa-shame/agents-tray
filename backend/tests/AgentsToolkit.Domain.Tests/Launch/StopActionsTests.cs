using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Domain.Tests.Launch;

public class StopActionsTests
{
    [Theory]
    [InlineData(StopAction.CloseTab, "closeTab")]
    [InlineData(StopAction.CloseWindow, "closeWindow")]
    public void Each_action_has_its_code_and_reads_back(StopAction action, string code)
    {
        Assert.Equal(code, StopActions.Code(action));
        Assert.Equal(action, StopActions.Parse(code));
        Assert.Equal(action, StopActions.Parse(" " + code.ToUpperInvariant() + " "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("closeEverything")]
    public void An_unknown_code_reads_as_none(string? code)
    {
        Assert.Null(StopActions.Parse(code));
    }
}
