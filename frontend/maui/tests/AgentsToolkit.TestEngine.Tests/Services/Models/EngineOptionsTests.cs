using AgentsToolkit.TestEngine.Services.Models;

namespace AgentsToolkit.TestEngine.Tests.Services.Models;

public class EngineOptionsTests
{
    private static readonly string Control = Path.Combine(Path.GetTempPath(), "sbx", "c");

    [Fact]
    public void Without_a_control_folder_there_is_no_engine()
    {
        Assert.Null(EngineOptions.Parse([]));
        Assert.Null(EngineOptions.Parse(["--show", EngineOptions.ArtifactsSwitch, "x"]));
        Assert.Null(EngineOptions.Parse([EngineOptions.ControlSwitch]));
    }

    [Fact]
    public void The_artifacts_default_to_the_control_folder_and_native_is_off()
    {
        var options = EngineOptions.Parse([EngineOptions.ControlSwitch, Control])!;

        Assert.Equal(Path.GetFullPath(Control), options.ControlDir);
        Assert.Equal(Path.Combine(Path.GetFullPath(Control), "artifacts"), options.ArtifactsDir);
        Assert.False(options.Native);
    }

    [Fact]
    public void Every_switch_is_read()
    {
        var artifacts = Path.Combine(Path.GetTempPath(), "out");
        var options = EngineOptions.Parse([
            "--show", EngineOptions.ControlSwitch, Control, EngineOptions.ArtifactsSwitch, artifacts,
            EngineOptions.NativeSwitch
        ])!;

        Assert.Equal(Path.GetFullPath(artifacts), options.ArtifactsDir);
        Assert.True(options.Native);
    }
}
