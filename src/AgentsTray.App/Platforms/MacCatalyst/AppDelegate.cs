using AgentsTray.UI.Platform;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace AgentsTray.App.Mac;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    private const string EscapeAction = "agentsTrayEscape:";

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    /// <summary>
    /// Esc, wherever the focus is in the card: UIKit asks every responder up the chain for key commands, and the app
    /// delegate is the last of them. A text box does not take Esc (priority over the system's behaviour).
    /// </summary>
    public override UIKeyCommand[] KeyCommands
    {
        get
        {
            var escape = UIKeyCommand.Create(UIKeyCommand.Escape, 0, new Selector(EscapeAction));
            escape.WantsPriorityOverSystemBehavior = true;
            return [escape];
        }
    }

    [Export(EscapeAction)]
    public void OnEscape(UIKeyCommand command) =>
        (IPlatformApplication.Current?.Services.GetService(typeof(IPlatformShell)) as MacShell)?.OnEscape();

    /// <summary>
    /// The app supports several scenes (the settings and history windows), so Catalyst's menu offers File › New Window (Cmd+N), which
    /// would ask for another card; it is taken out (its identifier is NewItem since Mac Catalyst 26, NewScene before).
    /// </summary>
    public override void BuildMenu(IUIMenuBuilder builder)
    {
        base.BuildMenu(builder);
        if (builder.System != UIMenuSystem.MainSystem)
        {
            return;
        }

        var newWindow = OperatingSystem.IsMacCatalystVersionAtLeast(26) ? UIMenuIdentifier.NewItem.GetConstant() : UIMenuIdentifier.NewScene.GetConstant();
        if (newWindow is not null)
        {
            builder.RemoveMenu(newWindow);
        }
    }
}

[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
