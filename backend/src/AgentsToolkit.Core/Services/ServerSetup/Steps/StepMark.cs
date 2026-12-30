namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>A line a step script prints for the tray: <c>agents-toolkit-&lt;Kind&gt;: &lt;Value&gt;</c>.</summary>
public sealed record StepMark(string Kind, string Value);
