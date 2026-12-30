namespace AgentsToolkit.Domain.Machines;

/// <summary>How the setup login reaches root on the server, as the probe found it.</summary>
public enum RootAccess
{
    /// <summary>The login is root.</summary>
    Root,

    /// <summary>sudo without a password (a NOPASSWD rule).</summary>
    SudoNoPassword,

    /// <summary>sudo with the login's password.</summary>
    SudoPassword
}
