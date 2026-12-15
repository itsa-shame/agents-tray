using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Agents.Antigravity;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Core.Services.Agents.Models;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.Launch;

/// <summary>The outcomes that start nothing: no terminal opens in these tests.</summary>
public class LaunchServiceTests
{
    private static LaunchService Make(TempDir dir, string cliPath)
    {
        var agents = AgentsService.For(new AgentMachine(HostOs.Windows, new LocatorFolders(dir.Path, null, null), null),
            new ClaudePaths(dir.Combine(".claude")), new CodexPaths(dir.Combine(".codex")),
            AntigravityPaths.For(dir.Path));
        var state = new AppState(new AppPaths(dir.Combine("data")), AppConfig.Defaults(dir.Path),
            AccountsState.Initial(DateTimeOffset.UtcNow), new UnsavedSettingsStore());
        var settings = new SettingsService(state, NullLogger<SettingsService>.Instance);
        return new LaunchService(agents, settings, new TrayCli(HostOs.Windows, cliPath),
            new ProcessLauncher(HostOs.Windows, NullLogger<ProcessLauncher>.Instance),
            NullLogger<LaunchService>.Instance);
    }

    [Fact]
    public void A_missing_folder_or_cli_stops_the_launch()
    {
        using var dir = new TempDir();
        var cli = dir.Combine("agents-tray-cli.exe");
        var service = Make(dir, cli);
        var gone = dir.Combine("gone");

        var noFolder = service.Launch(new LaunchRequest(gone, AccountsState.MainId, null));
        var noCli = service.Launch(new LaunchRequest(dir.Path, AccountsState.MainId, null));

        Assert.Equal(new LaunchOutcome.FolderMissing(gone), noFolder);
        Assert.Equal(new LaunchOutcome.CliMissing(cli), noCli);
        Assert.Equal(new LaunchOutcome.FolderMissing(gone), service.OpenFolder(gone));
    }

    [Fact]
    public void An_agent_not_found_on_windows_is_told_with_its_command()
    {
        using var dir = new TempDir();
        var service = Make(dir, dir.Write("agents-tray-cli.exe", ""));

        var outcome = service.Launch(new LaunchRequest(dir.Path, AccountsState.CodexMainId, null, AgentKind.Codex));

        Assert.Equal(new LaunchOutcome.AgentNotFound(AgentKind.Codex, "codex"), outcome);
        Assert.IsType<LaunchOutcome.ClaudeNotFound>(service.SetupToken());
    }

    [Fact]
    public void A_token_on_windows_needs_the_cli_that_keeps_its_window()
    {
        using var dir = new TempDir();
        var bin = Directory.CreateDirectory(Path.Combine(dir.Path, ".local", "bin")).FullName;
        File.WriteAllText(Path.Combine(bin, "claude.exe"), "");
        var cli = dir.Combine("agents-tray-cli.exe");

        Assert.Equal(new LaunchOutcome.CliMissing(cli), Make(dir, cli).SetupToken());
    }
}