namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>Which sudo a test server has.</summary>
internal enum SudoKind
{
    /// <summary>The distribution's classic sudo.</summary>
    Classic,

    /// <summary>None: only a root login can set it up.</summary>
    None,

    /// <summary>sudo-rs as <c>/usr/bin/sudo</c> (Ubuntu 26.04).</summary>
    Rs
}
