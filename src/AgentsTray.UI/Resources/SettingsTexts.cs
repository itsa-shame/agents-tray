using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.State;

namespace AgentsTray.UI.Resources;

/// <summary>The texts in the language of the settings in use, read again at each access (a language change shows at once).</summary>
public static class SettingsTexts
{
    extension(AppState state)
    {
        /// <summary>The texts in the chosen language.</summary>
        public Texts Texts => global::AgentsTray.UI.Resources.Texts.For(state.Config.Language);
    }

    extension(ISettingsService settings)
    {
        /// <summary>The texts in the chosen language.</summary>
        public Texts Texts => global::AgentsTray.UI.Resources.Texts.For(settings.Config.Language);
    }
}