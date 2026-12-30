using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Shell.Demo;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Subscriptions;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;
using AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     <c>--screenshots</c>' Add subscription window over the made-up servers (docs/remote-agents/ui.md): the machine
///     step for Codex (<c>add-subscription-*.png</c>), and in the dark run Claude's folder form on build box
///     (<c>add-subscription-folder-dark.png</c>), the main subscription's sign-in with its name there
///     (<c>add-subscription-sign-in-dark.png</c>) and a new server's access step (<c>add-subscription-server-dark.png</c>).
///     Nothing is sent: the shots stop before a call, and a new server's steps answer from made-up calls.
/// </summary>
internal sealed partial class TrayController
{
    private async Task CaptureAddSubscriptionAsync(string folder, string name, bool full,
        IReadOnlyList<Machine> machines, SessionsSnapshot scan)
    {
        var facts = new MachineFacts(machines, scan);
        await CaptureWizardAsync(ScreenshotWizard(AgentKind.Codex, facts),
            Path.Combine(folder, $"add-subscription-{name}.png"));
        if (!full) return;

        var claude = ScreenshotWizard(AgentKind.Claude, facts);
        claude.MachineOptions.First(option => option.Value == DemoMachines.BuildId).Choose
            .Execute(DemoMachines.BuildId);
        claude.NextCommand.Execute(null);
        claude.Folder.Name = "Team";
        await CaptureWizardAsync(claude, Path.Combine(folder, $"add-subscription-folder-{name}.png"));

        // Codex installed on build box and not signed in there: the main subscription's sign-in with its name.
        var notSignedIn = scan with
        {
            Servers = scan.Servers
                .Select(server => server.MachineId == DemoMachines.BuildId
                    ? server with { SignedIn = [AgentKind.Claude] }
                    : server)
                .ToList()
        };
        var codex = ScreenshotWizard(AgentKind.Codex, new MachineFacts(machines, notSignedIn));
        codex.MachineOptions.First(option => option.Value == DemoMachines.BuildId).Choose
            .Execute(DemoMachines.BuildId);
        codex.NextCommand.Execute(null);
        codex.SignInName = "Work";
        await CaptureWizardAsync(codex, Path.Combine(folder, $"add-subscription-sign-in-{name}.png"));

        // A new server: Add machine's access step under the window's header, the agent ticked for good.
        var antigravity = ScreenshotWizard(AgentKind.Antigravity, facts);
        antigravity.MachineOptions[^1].Choose.Execute(MachineOption.NewServer);
        antigravity.NextCommand.Execute(null);
        var server = antigravity.Server!;
        server.Address = "203.0.113.20";
        server.Login = "admin";
        server.NextCommand.Execute(null);
        server.TrustCommand.Execute(null);
        server.Name = "gpu box";
        await CaptureWizardAsync(antigravity, Path.Combine(folder, $"add-subscription-server-{name}.png"));
    }

    /// <summary>The window over the made-up machines; a new server's steps answer from made-up calls.</summary>
    private AddSubscriptionViewModel ScreenshotWizard(AgentKind agent, MachineFacts facts)
    {
        var wizard = new AddSubscriptionViewModel(agent, _actions, _state.Texts,
            embedding => new AddMachineViewModel(new DemoMachineActions(BackendBuild.Current), _state.Texts,
                [AgentKind.Claude], embedding));
        wizard.Show(facts);
        return wizard;
    }

    private async Task CaptureWizardAsync(AddSubscriptionViewModel wizard, string path)
    {
        var window = OpenPanel("add-subscription", new AddSubscriptionView(wizard), wizard.Title,
            AddSubscriptionView.WindowSize);
        await CapturePanelAsync(() => window.Content, path);
        window.Close();
    }
}
