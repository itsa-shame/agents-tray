using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Cli.Commands;

/// <summary>How an install got onto the machine, in English: the CLI's terminals and log speak English only.</summary>
internal static class InstallMethodNames
{
    public static string Of(InstallMethod method)
    {
        return method switch
        {
            InstallMethod.Native => "native installer",
            InstallMethod.Npm => "npm",
            InstallMethod.Bun => "bun",
            InstallMethod.LegacyLocal => "old local install",
            InstallMethod.Homebrew => "Homebrew",
            InstallMethod.WinGet => "WinGet",
            InstallMethod.SystemPackage => "system package",
            InstallMethod.Standalone => "standalone installer",
            InstallMethod.Script => "install script",
            _ => "other"
        };
    }
}