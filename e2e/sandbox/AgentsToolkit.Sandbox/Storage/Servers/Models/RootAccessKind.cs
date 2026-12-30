namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>How a setup login reaches root.</summary>
public enum RootAccessKind
{
    SudoPassword,
    SudoNoPassword,
    Root,
    NoSudo,
    NotAllowed
}
