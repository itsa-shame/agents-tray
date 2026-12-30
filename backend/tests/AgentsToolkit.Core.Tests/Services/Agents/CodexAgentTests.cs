using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;

namespace AgentsToolkit.Core.Tests.Services.Agents;

public class CodexAgentTests
{
    private static CodexAgent Agent(HostOs os, LocatorFolders folders, string? pathVariable, string? home = null)
    {
        return new CodexAgent(new CodexPaths(home ?? Path.Combine(folders.Home, ".codex")),
            new AgentMachine(os, folders, pathVariable));
    }

    [Fact]
    public void Windows_prefers_the_standalone_codex_then_a_native_exe_on_path_over_an_npm_shim()
    {
        using var root = new TempDir();
        var bin = root.Combine("bin");
        var shim = root.Write(Path.Combine("Roaming", "npm", "codex.cmd"), "");
        var folders = new LocatorFolders(root.Path, root.Combine("Local"), root.Combine("Roaming"));

        Assert.Equal(shim, Agent(HostOs.Windows, folders, null).FindExecutable());

        var onPath = root.Write(Path.Combine("bin", "codex.exe"), "");
        root.Write(Path.Combine("bin", "codex.cmd"), "");
        Assert.Equal(onPath, Agent(HostOs.Windows, folders, bin).FindExecutable());

        var standalone = root.Write(Path.Combine("Local", "Programs", "OpenAI", "Codex", "bin", "codex.exe"), "");
        Assert.Equal(standalone, Agent(HostOs.Windows, folders, bin).FindExecutable());
    }

    [Fact]
    public void Macos_and_linux_look_in_local_bin_then_the_package_managers_folders()
    {
        // The order only: the machine running the tests may have a real codex in one of these folders.
        const string home = "/home/user";
        var agent = Agent(HostOs.Linux, new LocatorFolders(home, null, null), null);

        Assert.Equal(
        [
            Path.Combine(home, ".local", "bin", "codex"),
            Path.Combine("/", "opt", "homebrew", "bin", "codex"),
            Path.Combine("/", "usr", "local", "bin", "codex"),
            Path.Combine("/", "usr", "bin", "codex"),
            Path.Combine(home, ".npm-global", "bin", "codex"),
            Path.Combine(home, ".bun", "bin", "codex")
        ], agent.Candidates());
        Assert.Equal("codex", agent.CommandName);
    }

    [Fact]
    public void A_sandbox_s_system_root_moves_the_package_managers_folders()
    {
        const string home = "/tmp/sbx/home";
        const string system = "/tmp/sbx/system";
        var agent = Agent(HostOs.Linux, new LocatorFolders(home, null, null, system), null);

        Assert.Contains(Path.Combine(system, "usr", "local", "bin", "codex"), agent.Candidates());
        Assert.DoesNotContain(agent.Candidates(), candidate => candidate.StartsWith("/usr", StringComparison.Ordinal));
    }

    [Fact]
    public void Codex_is_signed_in_once_its_auth_file_exists()
    {
        using var dir = new TempDir();
        var agent = Agent(HostOs.Linux, new LocatorFolders(dir.Path, null, null), null, dir.Combine("codex"));
        dir.Write(Path.Combine("codex", "sessions", "x.txt"), "");

        var before = agent.IsSignedIn();
        dir.Write(Path.Combine("codex", "auth.json"), "{}");

        Assert.False(before);
        Assert.True(agent.IsSignedIn());
    }
}