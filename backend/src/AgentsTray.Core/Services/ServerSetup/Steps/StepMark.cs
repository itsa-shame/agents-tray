namespace AgentsTray.Core.Services.ServerSetup.Steps;

/// <summary>A line a step script prints for the tray: <c>agents-tray-&lt;Kind&gt;: &lt;Value&gt;</c>.</summary>
public sealed record StepMark(string Kind, string Value);
