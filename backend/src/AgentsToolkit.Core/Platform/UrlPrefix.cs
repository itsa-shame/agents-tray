namespace AgentsToolkit.Core.Platform;

/// <summary>One mapping of a <see cref="UrlRewrite" />: a URL that starts with <see cref="From" /> goes to <see cref="To" />.</summary>
public sealed record UrlPrefix(string From, string To);
