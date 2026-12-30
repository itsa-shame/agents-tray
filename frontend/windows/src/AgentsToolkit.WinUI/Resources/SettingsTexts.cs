using AgentsToolkit.Protocol;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>The app's texts in the language the backend's settings choose.</summary>
public static class SettingsTexts
{
    extension(IBackendState state)
    {
        public Texts Texts => global::AgentsToolkit.WinUI.Resources.Texts.For(state.Config.Language);
    }
}
