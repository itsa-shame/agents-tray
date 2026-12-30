using AgentsToolkit.Core.Platform;

namespace AgentsToolkit.Core.Tests.Platform;

public class ProcessScopeTests
{
    private static readonly ProcessScope Scope = new(Machine.SandboxVariable, "/tmp/sbx/sandbox.json");

    [Fact]
    public void Only_a_process_with_the_same_value_is_in_scope()
    {
        Assert.True(Scope.Includes(new Dictionary<string, string> { [Machine.SandboxVariable] = "/tmp/sbx/sandbox.json" }));
        Assert.False(Scope.Includes(new Dictionary<string, string> { [Machine.SandboxVariable] = "/tmp/other.json" }));
        Assert.False(Scope.Includes(new Dictionary<string, string>()));
        Assert.False(Scope.Includes(null));
    }
}
