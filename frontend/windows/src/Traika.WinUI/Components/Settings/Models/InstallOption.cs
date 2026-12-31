using Traika.Domain.Installations;

namespace Traika.WinUI.Components.Settings.Models;

/// <summary>A method the install select offers.</summary>
public sealed record InstallOption(InstallMethod Method, string Text);