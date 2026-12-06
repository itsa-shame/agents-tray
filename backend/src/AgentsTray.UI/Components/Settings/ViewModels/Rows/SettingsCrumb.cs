using System.Windows.Input;
using AgentsTray.UI.Components.Settings.Models;

namespace AgentsTray.UI.Components.Settings.ViewModels.Rows;

/// <summary>A breadcrumb over the page: the section above it (tap opens it) or the page itself.</summary>
public sealed record SettingsCrumb(SettingsPageId Page, string Title, ICommand Select);