using AgentsToolkit.Protocol;

namespace AgentsToolkit.UI.Resources;

/// <summary>The app's texts in the language the backend's settings choose.</summary>
public static class SettingsTexts
{
    extension(IBackendState state)
    {
        public Texts Texts => global::AgentsToolkit.UI.Resources.Texts.For(state.Config.Language);
    }
}
