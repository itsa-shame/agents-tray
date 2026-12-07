using System.Xml.Linq;

namespace AgentsTray.SwiftGen.Emitting;

/// <summary>A .resx file's texts in file order: each &lt;data&gt; name and its value.</summary>
public static class Resources
{
    public static IReadOnlyList<(string Name, string Value)> Read(string path)
    {
        if (!File.Exists(path)) throw new InvalidOperationException($"the texts are missing: {path}");

        return XDocument.Load(path).Root!.Elements("data")
            .Where(data => data.Attribute("type") is null)
            .Select(data => ((string)data.Attribute("name")!, data.Element("value")?.Value ?? ""))
            .ToList();
    }
}
