namespace AgentsTray.Core.Services.Installations.Models;

/// <summary>Why an install cannot be moved to another version from the app.</summary>
public enum SwitchBlock
{
    /// <summary>Homebrew keeps only a cask's newest version.</summary>
    HomebrewKeepsNewest,

    /// <summary>apt / dnf / apk: the distribution's package manager picks versions, with administrator rights.</summary>
    SystemPackage,

    /// <summary>A binary the app does not know how it got there.</summary>
    UnknownInstall,

    /// <summary>The tool the method needs (npm, bun, winget) is not on PATH.</summary>
    ToolMissing
}