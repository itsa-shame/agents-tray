namespace AgentsToolkit.Sandbox.Services.ServerSetup.Models;

/// <summary>The setup scripts a fake server plays (Core's Services/ServerSetup/Scripts), and one it does not know.</summary>
public enum StepKind
{
    Probe,
    RootCheck,
    Prepare,
    Packages,
    ServiceUser,
    Linger,
    InstallHelper,
    Agent,
    Helper,
    Unknown
}
