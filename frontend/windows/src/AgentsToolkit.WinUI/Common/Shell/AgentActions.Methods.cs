using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common.Platform;
using AgentsToolkit.WinUI.Resources;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>The launch methods: the apps, a subscription's own method, the plugins, and what a launch in one tells.</summary>
public sealed partial class AgentActions
{
    /// <summary>Opens Settings › Launch › Method (the shell sets it).</summary>
    public Action OpenMethodSettings { get; set; } = () => { };

    /// <summary>The apps the backend found (the card and the settings read them); throws when it cannot answer.</summary>
    public Task<LaunchAppsSnapshot> LaunchAppsAsync(bool fresh)
    {
        return backend.Launch.AppsAsync(fresh);
    }

    public Task<HelperInstallOutcome> InstallHelperAsync(string appId)
    {
        return backend.Launch.InstallHelperAsync(appId);
    }

    /// <summary>A tile's "Launch in": its own method (an app's code), or null to follow the default; saved at once.</summary>
    public void SetSubscriptionLaunch(string? machineId, AgentKind agent, string accountId, string? appId)
    {
        Change(() => backend.Settings.SetSubscriptionLaunchAsync(machineId, agent, accountId, appId));
    }

    /// <summary>An IDE launch no plugin took (<c>launch.helperSilent</c>): told on the UI thread.</summary>
    public void TellHelperSilent(HelperSilence silence, LaunchAppsSnapshot? apps)
    {
        var name = apps is null ? silence.AppId : T.AppName(apps, silence.AppId);
        if (!host.Dispatcher.TryEnqueue(() => _ = InfoAsync(T.LaunchError, Texts.Fill(T.HelperSilentText, name))))
            _logger.LogError("launch: the UI thread is gone, the silent helper stays untold");
    }

    /// <summary>
    ///     The prompt of a session an agent asked for did not get into its input (<c>launch.promptNotTyped</c>): told on the
    ///     UI thread, with the prompt to copy.
    /// </summary>
    public void TellPromptNotTyped(UntypedPrompt untyped)
    {
        if (!host.Dispatcher.TryEnqueue(() => _ = OfferPromptAsync(untyped)))
            _logger.LogError("launch: the UI thread is gone, a prompt that was not typed stays untold");
    }

    private async Task OfferPromptAsync(UntypedPrompt untyped)
    {
        var text = untyped.Outcome == PromptOutcome.NotOpened ? T.PromptNotOpenedText : T.PromptNotTypedText;
        var message = Texts.Fill(text, AgentKinds.DisplayName(untyped.Agent), untyped.Folder);
        if (await ConfirmAsync(T.PromptNotTypedTitle, message, T.CopyPrompt) && !ClipboardText.TrySet(untyped.Prompt))
            await InfoAsync(T.ActionError);
    }

    public async Task<bool> CopyTokenAsync(string id, bool entry)
    {
        try
        {
            var text = await backend.Settings.AgentTokenAsync(id);
            return ClipboardText.TrySetSecret(entry ? text.Entry : text.Token);
        }
        catch (BackendException error)
        {
            _logger.LogWarning("settings: a token was not copied: {Message}", error.Message);
            return false;
        }
    }

    /// <summary>A launch method gone, or an IDE without the plugin: said, with the way to the Method page.</summary>
    private async Task TellMethodAsync(string message)
    {
        if (await ConfirmAsync(T.LaunchError, message, T.OpenMethodSettings)) OpenMethodSettings();
    }

    private async Task TellAppMissingAsync(LaunchOutcome.AppMissing missing)
    {
        LaunchAppsSnapshot? apps = null;
        try
        {
            apps = await LaunchAppsAsync(false);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "launch: the apps could not be read");
        }

        var name = apps is null ? missing.AppId : T.AppName(apps, missing.AppId);
        await TellMethodAsync(Texts.Fill(T.AppMissingText, name));
    }
}
