using AgentsToolkit.WinUI.TestEngine.Services.Ui;
using AgentsToolkit.WinUI.TestEngine.Services.Ui.Models;
using Microsoft.UI.Xaml.Controls;

namespace AgentsToolkit.WinUI.TestEngine.Commands.Models;

/// <summary>One look at a waited-for control: whether the wait is over, and its properties as seen. UI thread only.</summary>
public sealed record WaitCheck(bool Done, IReadOnlyDictionary<string, object?>? Props)
{
    public static WaitCheck Of(UiTarget target, WaitCondition condition)
    {
        var element = ElementFinder.FindOne(target);
        var props = element is null ? null : ElementProps.Of(element);
        var shown = element is not null && VisualTree.IsShown(element);
        var enabled = element is not Control { IsEnabled: false };
        var reached = condition.State switch
        {
            "attached" => element is not null,
            "detached" => element is null,
            "visible" => shown,
            "hidden" => !shown,
            "enabled" => element is not null && enabled,
            "actionable" => shown && enabled,
            _ => element is not null && !enabled
        };
        return new WaitCheck(reached && condition.TextMatches(props) && condition.ValuesMatch(props), props);
    }
}
