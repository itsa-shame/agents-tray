using AgentsTray.Core.Services.Installations.Models;

namespace AgentsTray.UI.Components.Settings.Models;

/// <summary>A method the install select offers.</summary>
public sealed record InstallOption(InstallMethod Method, string Text);