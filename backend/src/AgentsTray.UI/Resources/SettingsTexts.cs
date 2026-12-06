using AgentsTray.Protocol;

namespace AgentsTray.UI.Resources;

/// <summary>The app's texts in the language the backend's settings choose.</summary>
public static class SettingsTexts
{
    extension(IBackendState state)
    {
        public Texts Texts => global::AgentsTray.UI.Resources.Texts.For(state.Config.Language);
    }
}
