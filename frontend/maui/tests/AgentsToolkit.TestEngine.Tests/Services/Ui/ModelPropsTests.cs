using System.Windows.Input;
using AgentsToolkit.TestEngine.Services.Ui;

namespace AgentsToolkit.TestEngine.Tests.Services.Ui;

public class ModelPropsTests
{
    [Fact]
    public void Plain_values_and_those_of_held_records_are_read_commands_and_classes_are_not()
    {
        var item = new Item(new Row("Explaining the build", true, 40.0, Kind.Claude), new Commands(), new Texts(), 3);

        var model = ModelProps.Of(item);

        Assert.Equal("Explaining the build", model["Row.Title"]);
        Assert.Equal(true, model["Row.Working"]);
        Assert.Equal(40.0, model["Row.Percent"]);
        Assert.Equal("Claude", model["Row.Agent"]);
        Assert.Equal(3, model["Count"]);
        Assert.DoesNotContain(model.Keys, key => key.StartsWith("Commands", StringComparison.Ordinal));
        Assert.DoesNotContain(model.Keys, key => key.StartsWith("T.", StringComparison.Ordinal));
        Assert.False(model.ContainsKey("T"));
    }

    private enum Kind
    {
        Claude
    }

    private sealed record Row(string Title, bool Working, double Percent, Kind Agent);

    private sealed record Commands
    {
        public ICommand? Focus { get; init; }
    }

    /// <summary>Like the app's texts: a class with many strings, not part of what a row shows.</summary>
    private sealed class Texts
    {
        public string Working => "working";
    }

    private sealed record Item(Row Row, Commands Commands, Texts T, int Count);
}
