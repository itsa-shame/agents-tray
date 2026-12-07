using System.Windows.Input;
using AgentsTray.WinUI.Components.Settings.Models;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>A breadcrumb over the page: the section above it (tap opens it) or the page itself.</summary>
public sealed record SettingsCrumb(SettingsPageId Page, string Title, ICommand Select);