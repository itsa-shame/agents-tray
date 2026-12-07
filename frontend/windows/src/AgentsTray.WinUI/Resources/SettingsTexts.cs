using AgentsTray.Protocol;

namespace AgentsTray.WinUI.Resources;

/// <summary>The app's texts in the language the backend's settings choose.</summary>
public static class SettingsTexts
{
    extension(IBackendState state)
    {
        public Texts Texts => global::AgentsTray.WinUI.Resources.Texts.For(state.Config.Language);
    }
}
