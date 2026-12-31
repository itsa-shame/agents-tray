using System.Windows.Input;
using Traika.WinUI.Components.Settings.Models;

namespace Traika.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>A breadcrumb over the page: the section above it (tap opens it) or the page itself.</summary>
public sealed record SettingsCrumb(SettingsPageId Page, string Title, ICommand Select);