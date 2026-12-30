namespace AgentsToolkit.Domain.Machines;

/// <summary>How the setup login of the Add machine form proves itself (docs/remote-agents/PLAN.md, Setting a machine up).</summary>
public enum SetupAuth
{
    /// <summary>A password, typed into the form: ssh asks the tray's CLI for it (askpass); sudo gets it on stdin.</summary>
    Password,

    /// <summary>A private key file on this computer (<see cref="SetupLogin.IdentityFile" />); a sudo password is optional.</summary>
    KeyFile,

    /// <summary>Whatever the user's own SSH configuration and agent offer for that host; a sudo password is optional.</summary>
    SshConfig
}
