namespace AgentsToolkit.WinUI.Components.Machines.Models;

/// <summary>A line of a probe's findings: what (System:) and what was found (Ubuntu 26.04 LTS (x86_64)).</summary>
public sealed record ProbeFinding(string Label, string Value);
