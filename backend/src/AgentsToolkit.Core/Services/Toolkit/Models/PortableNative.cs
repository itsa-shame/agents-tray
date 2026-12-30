namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>An entry's own text, with the name of the format it is in (a store's constant).</summary>
public sealed record PortableNative(string Format, string Text);
