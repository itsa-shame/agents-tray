using AgentsToolkit.TestEngine.Services.Models;
using AgentsToolkit.TestEngine.Services.Ui;
using AgentsToolkit.UI.Common.Controls;

namespace AgentsToolkit.TestEngine.Tests.Services.Ui;

public class HoversTests
{
    [Fact]
    public void Hovering_a_control_puts_the_row_above_it_that_reacts_to_the_pointer_into_its_hovered_state()
    {
        var button = new Button();
        var row = HoverRow(button);

        Hovers.Hover(button, leave: false);
        Assert.Equal(HoverBehavior.PointerOver, CurrentState(row));

        Hovers.Hover(button, leave: true);
        Assert.Equal(HoverBehavior.Normal, CurrentState(row));
    }

    [Fact]
    public void A_control_with_nothing_above_it_that_reacts_to_the_pointer_cannot_be_hovered()
    {
        var label = new Label();
        _ = new ContentView { Content = label };

        var error = Assert.Throws<EngineException>(() => Hovers.Hover(label, leave: false));

        Assert.Equal(RpcErrorCodes.NotActionable, error.Code);
    }

    /// <summary>Like a session row: a border that reacts to the pointer, with its states, holding a button.</summary>
    private static Border HoverRow(View content)
    {
        var row = new Border { Content = new Grid { Children = { content } } };
        row.Behaviors.Add(new HoverBehavior());
        var states = new VisualStateGroup { Name = "CommonStates" };
        states.States.Add(new VisualState { Name = HoverBehavior.Normal });
        states.States.Add(new VisualState { Name = HoverBehavior.PointerOver });
        VisualStateManager.SetVisualStateGroups(row, [states]);
        return row;
    }

    private static string? CurrentState(VisualElement element)
    {
        return VisualStateManager.GetVisualStateGroups(element).Single().CurrentState?.Name;
    }
}
