using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class SwitchPlansTests
{
    private static readonly Func<string, string?> Tools = tool => tool switch
    {
        "npm" => "/usr/bin/npm",
        "bun" => "/home/user/.bun/bin/bun",
        "winget" => @"C:\Users\user\AppData\Local\Microsoft\WindowsApps\winget.exe",
        _ => null
    };

    [Fact]
    public void Claude_native_runs_claude_install_with_the_version()
    {
        var install = new AgentInstall(AgentKind.Claude, InstallMethod.Native, "/home/user/.local/bin/claude",
            "2.1.332");

        var plan = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(install, "2.1.330", HostOs.Linux, Tools));

        Assert.Equal("/home/user/.local/bin/claude", plan.Spec.FileName);
        Assert.Equal(["install", "2.1.330"], plan.Spec.Arguments);
    }

    [Fact]
    public void Npm_installs_into_the_install_s_own_prefix()
    {
        var unix = new AgentInstall(AgentKind.Codex, InstallMethod.Npm, "/opt/node/bin/codex", "0.171.0")
            { PackageId = "@openai/codex" };

        var plan = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(unix, "0.170.0", HostOs.Linux, Tools));

        Assert.Equal("/usr/bin/npm", plan.Spec.FileName);
        Assert.Equal(["install", "--global", "--prefix", "/opt/node", "@openai/codex@0.170.0"], plan.Spec.Arguments);
    }

    [Fact]
    public void Npm_on_windows_takes_the_shim_folder_as_the_prefix()
    {
        var install = new AgentInstall(AgentKind.Claude, InstallMethod.Npm,
            @"C:\Users\user\AppData\Roaming\npm\claude.cmd", "2.1.300")
        {
            PackageId = "@anthropic-ai/claude-code"
        };

        var plan = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(install, "2.1.290", HostOs.Windows,
            _ => @"C:\Program Files\nodejs\npm.cmd"));

        Assert.Equal(
        [
            "install", "--global", "--prefix", @"C:\Users\user\AppData\Roaming\npm", "@anthropic-ai/claude-code@2.1.290"
        ], plan.Spec.Arguments);
    }

    [Fact]
    public void Bun_and_winget_use_their_own_commands()
    {
        var bun = new AgentInstall(AgentKind.Codex, InstallMethod.Bun, "/home/user/.bun/bin/codex", "0.168.0")
            { PackageId = "@openai/codex" };
        var winget = new AgentInstall(AgentKind.Antigravity, InstallMethod.WinGet, @"C:\links\agy.exe", "1.5.19")
            { PackageId = "Google.AntigravityCLI" };

        var bunPlan = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(bun, "0.167.0", HostOs.Linux, Tools));
        var wingetPlan = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(winget, "1.5.18", HostOs.Windows, Tools));

        Assert.Equal(["add", "--global", "@openai/codex@0.167.0"], bunPlan.Spec.Arguments);
        Assert.Equal(["install", "--id", "Google.AntigravityCLI", "--exact", "--version", "1.5.18", "--force"],
            wingetPlan.Spec.Arguments);
    }

    [Fact]
    public void Codex_standalone_reruns_its_official_installer_with_the_release()
    {
        var install = new AgentInstall(AgentKind.Codex, InstallMethod.Standalone, "/home/user/.local/bin/codex",
            "0.172.0");

        var unix = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(install, "0.171.0", HostOs.MacOS, Tools));
        var windows = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(install with { Executable = @"C:\codex.exe" },
            "0.171.0", HostOs.Windows, Tools));

        Assert.Equal(["-c", "curl -fsSL https://chatgpt.com/codex/install.sh | sh -s -- --release 0.171.0"],
            unix.Spec.Arguments);
        Assert.Equal("powershell.exe", windows.Spec.FileName);
        Assert.Equal("$env:CODEX_RELEASE='0.171.0'; irm https://chatgpt.com/codex/install.ps1 | iex",
            windows.Spec.Arguments[^1]);
    }

    [Fact]
    public void Antigravity_script_install_swaps_its_binary()
    {
        var install = new AgentInstall(AgentKind.Antigravity, InstallMethod.Script, @"C:\agy\bin\agy.exe", "1.5.19");

        Assert.Equal(new SwitchPlan.ReplaceAgy(@"C:\agy\bin\agy.exe"),
            SwitchPlans.For(install, "1.5.17", HostOs.Windows, Tools));
    }

    [Theory]
    [InlineData(InstallMethod.Homebrew, SwitchBlock.HomebrewKeepsNewest)]
    [InlineData(InstallMethod.SystemPackage, SwitchBlock.SystemPackage)]
    [InlineData(InstallMethod.Other, SwitchBlock.UnknownInstall)]
    public void Installs_without_a_way_to_pick_a_version_say_why(InstallMethod method, SwitchBlock reason)
    {
        var install = new AgentInstall(AgentKind.Claude, method, "/usr/bin/claude", "2.1.330");

        Assert.Equal(new SwitchPlan.Unsupported(reason), SwitchPlans.For(install, "2.1.320", HostOs.Linux, Tools));
    }

    [Fact]
    public void A_missing_tool_is_named()
    {
        var install = new AgentInstall(AgentKind.Codex, InstallMethod.Npm, "/opt/node/bin/codex", "0.171.0")
            { PackageId = "@openai/codex" };

        Assert.Equal(new SwitchPlan.Unsupported(SwitchBlock.ToolMissing, "npm"),
            SwitchPlans.For(install, "0.170.0", HostOs.Linux, _ => null));
    }

    [Fact]
    public void A_version_that_is_not_one_is_refused()
    {
        var install = new AgentInstall(AgentKind.Claude, InstallMethod.Native, "/home/user/.local/bin/claude",
            "2.1.332");

        Assert.Throws<ArgumentException>(() => SwitchPlans.For(install, "2.1.330; rm -rf ~", HostOs.Linux, Tools));
    }

    [Fact]
    public void The_command_line_shown_quotes_what_needs_it()
    {
        var install = new AgentInstall(AgentKind.Codex, InstallMethod.Standalone, "/x/codex", "0.172.0");
        var plan = Assert.IsType<SwitchPlan.Run>(SwitchPlans.For(install, "0.171.0", HostOs.Linux, Tools));

        Assert.Equal("/bin/sh -c 'curl -fsSL https://chatgpt.com/codex/install.sh | sh -s -- --release 0.171.0'",
            plan.Display);
    }
}