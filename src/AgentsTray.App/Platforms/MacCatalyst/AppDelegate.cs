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
}

[Register("SceneDelegate")]
public class SceneDelegate : MauiUISceneDelegate
{
}
