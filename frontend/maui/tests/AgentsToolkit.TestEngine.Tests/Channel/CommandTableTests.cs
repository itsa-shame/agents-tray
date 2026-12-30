using AgentsToolkit.TestEngine.Channel;
using AgentsToolkit.TestEngine.Services.Models;

namespace AgentsToolkit.TestEngine.Tests.Channel;

public class CommandTableTests
{
    [Fact]
    public async Task A_method_runs_its_handler_and_an_unknown_one_is_method_not_found()
    {
        var table = new CommandTable().Add("hello", (_, _) => Task.FromResult<object?>("hi"));

        Assert.Equal("hi", await table.InvokeAsync("hello", RpcParams.Empty, CancellationToken.None));
        Assert.Equal(["hello"], table.Methods);
        // Refused before any handler runs, on the caller's thread.
        var error = Assert.Throws<EngineException>(() =>
        {
            _ = table.InvokeAsync("nope", RpcParams.Empty, CancellationToken.None);
        });
        Assert.Equal(RpcErrorCodes.MethodNotFound, error.Code);
    }

    [Fact]
    public void A_method_registered_twice_is_a_mistake()
    {
        var table = new CommandTable().Add("hello", (_, _) => Task.FromResult<object?>(null));

        Assert.Throws<InvalidOperationException>(() => table.Add("hello", (_, _) => Task.FromResult<object?>(null)));
    }
}
