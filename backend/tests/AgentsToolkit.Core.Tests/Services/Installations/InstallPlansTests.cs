using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Installations.Abstractions;
using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Installations.Plans;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Tests.Services.Installations;

public class InstallPlansTests
{
    private static readonly Func<string, string?> Everything = tool => tool switch
    {
        "npm" => "/usr/local/bin/npm",
        "brew" => "/opt/homebrew/bin/brew",
        "curl" => "/usr/bin/curl",
        "bash" => "/bin/bash",
        "sh" => "/bin/sh",
        "winget" => @"C:\Users\user\AppData\Local\Microsoft\WindowsApps\winget.exe",
        "powershell" => @"C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe",
        _ => null
    };

    private static readonly Func<string, string?> Nothing = _ => null;

    private static IAgentInstallation Of(AgentKind agent)
    {
        return TestAgents.Find(agent).Installation;
    }

    [Theory]
    [InlineData(AgentKind.Claude, HostOs.MacOS,
        new[] { InstallMethod.Native, InstallMethod.Npm, InstallMethod.Homebrew })]
    [InlineData(AgentKind.Claude, HostOs.Windows,
        new[] { InstallMethod.Native, InstallMethod.Npm, InstallMethod.WinGet })]
    [InlineData(AgentKind.Claude, HostOs.Linux, new[] { InstallMethod.Native, InstallMethod.Npm })]
    [InlineData(AgentKind.Codex, HostOs.MacOS,
        new[] { InstallMethod.Standalone, InstallMethod.Npm, InstallMethod.Homebrew })]
    [InlineData(AgentKind.Antigravity, HostOs.Windows, new[] { InstallMethod.Script, InstallMethod.WinGet })]
    [InlineData(AgentKind.Antigravity, HostOs.Linux, new[] { InstallMethod.Script })]
    public void Offers_the_documented_methods_the_agent_s_own_installer_first(AgentKind agent, HostOs os,
        InstallMethod[] expected)
    {
        Assert.Equal(expected, InstallPlans.Methods(Of(agent), os));
    }

    [Theory]
    [InlineData(AgentKind.Claude, "curl -fsSL https://claude.ai/install.sh | bash")]
    [InlineData(AgentKind.Codex, "curl -fsSL https://chatgpt.com/codex/install.sh | sh")]
    [InlineData(AgentKind.Antigravity, "curl -fsSL https://antigravity.google/cli/install.sh | bash")]
    public void The_own_installer_on_macOS_and_Linux_is_its_script_through_sh(AgentKind agent, string script)
    {
        var plan = Assert.IsType<SwitchPlan.Run>(InstallPlans.For(Of(agent), Of(agent).OwnMethod, HostOs.MacOS,
            Everything));

        Assert.Equal("/bin/sh", plan.Spec.FileName);
        Assert.Equal(["-c", script], plan.Spec.Arguments);
    }

    [Theory]
    [InlineData(AgentKind.Claude, "irm https://claude.ai/install.ps1 | iex")]
    [InlineData(AgentKind.Codex, "irm https://chatgpt.com/codex/install.ps1 | iex")]
    [InlineData(AgentKind.Antigravity, "irm https://antigravity.google/cli/install.ps1 | iex")]
    public void The_own_installer_on_Windows_runs_in_powershell(AgentKind agent, string script)
    {
        var plan = Assert.IsType<SwitchPlan.Run>(InstallPlans.For(Of(agent), Of(agent).OwnMethod, HostOs.Windows,
            Everything));

        Assert.EndsWith("powershell.exe", plan.Spec.FileName, StringComparison.Ordinal);
        Assert.Equal(["-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", script], plan.Spec.Arguments);
    }

    [Fact]
    public void Package_managers_install_the_agent_s_package()
    {
        var npm = Assert.IsType<SwitchPlan.Run>(InstallPlans.For(Of(AgentKind.Codex), InstallMethod.Npm, HostOs.Linux,
            Everything));
        var brew = Assert.IsType<SwitchPlan.Run>(InstallPlans.For(Of(AgentKind.Antigravity), InstallMethod.Homebrew,
            HostOs.MacOS, Everything));
        var winget =
            Assert.IsType<SwitchPlan.Run>(InstallPlans.For(Of(AgentKind.Claude), InstallMethod.WinGet, HostOs.Windows,
                Everything));

        Assert.Equal(["install", "--global", "@openai/codex"], npm.Spec.Arguments);
        Assert.Equal("/usr/local/bin/npm", npm.Spec.FileName);
        Assert.Equal(["install", "--cask", "antigravity-cli"], brew.Spec.Arguments);
        Assert.Equal(["install", "--id", "Anthropic.ClaudeCode", "--exact"], winget.Spec.Arguments);
        Assert.Equal("/opt/homebrew/bin/brew install --cask antigravity-cli", brew.Display);
    }

    [Fact]
    public void A_missing_tool_says_which()
    {
        var npm = Assert.IsType<SwitchPlan.Unsupported>(InstallPlans.For(Of(AgentKind.Claude), InstallMethod.Npm,
            HostOs.MacOS, Nothing));
        var script =
            Assert.IsType<SwitchPlan.Unsupported>(InstallPlans.For(Of(AgentKind.Claude), InstallMethod.Native, HostOs.Linux,
                Nothing));

        Assert.Equal(SwitchBlock.ToolMissing, npm.Reason);
        Assert.Equal("npm", npm.Tool);
        Assert.Equal("curl", script.Tool);
    }

    [Fact]
    public void A_method_not_offered_is_refused()
    {
        var npm = Assert.IsType<SwitchPlan.Unsupported>(InstallPlans.For(Of(AgentKind.Antigravity), InstallMethod.Npm,
            HostOs.MacOS, Everything));
        var winget =
            Assert.IsType<SwitchPlan.Unsupported>(InstallPlans.For(Of(AgentKind.Claude), InstallMethod.WinGet, HostOs.MacOS,
                Everything));

        Assert.Equal(SwitchBlock.UnknownInstall, npm.Reason);
        Assert.Equal(SwitchBlock.UnknownInstall, winget.Reason);
    }

    [Theory]
    [InlineData("native", InstallMethod.Native)]
    [InlineData("homebrew", InstallMethod.Homebrew)]
    [InlineData("WinGet", InstallMethod.WinGet)]
    public void Method_codes_round_trip(string code, InstallMethod method)
    {
        Assert.Equal(method, InstallPlans.Parse(code));
        Assert.Equal(code.ToLowerInvariant(), InstallPlans.Code(method));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("apt")]
    public void Anything_else_is_no_method(string? code)
    {
        Assert.Null(InstallPlans.Parse(code));
    }
}