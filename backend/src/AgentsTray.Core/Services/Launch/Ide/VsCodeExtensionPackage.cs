using System.IO.Compression;
using System.Reflection;
using System.Text;

namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>
///     The tray's VS Code extension as a .vsix (an OPC zip: the content types, the manifest, the extension's files under
///     extension/), written from the files of helpers/vscode embedded in Core, so no Node toolchain builds it.
/// </summary>
public static class VsCodeExtensionPackage
{
    /// <summary>The embedded files' names under this prefix: helpers/vscode's files.</summary>
    public const string ResourcePrefix = "ide-helper/vscode/";

    private const string ContentTypes =
        """
        <?xml version="1.0" encoding="utf-8"?>
        <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension=".json" ContentType="application/json"/><Default Extension=".js" ContentType="application/javascript"/><Default Extension=".md" ContentType="text/markdown"/><Default Extension=".vsixmanifest" ContentType="text/xml"/></Types>
        """;

    /// <summary>The extension's files: name (relative to helpers/vscode) and content.</summary>
    public static IReadOnlyList<(string Name, byte[] Content)> Files()
    {
        var assembly = typeof(VsCodeExtensionPackage).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(name => (name[ResourcePrefix.Length..], Read(assembly, name)))
            .ToList();
    }

    /// <summary>Writes the .vsix to <paramref name="path" /> (replaced when it is there).</summary>
    /// <exception cref="IOException">The file could not be written, or the build carries no extension.</exception>
    public static void Write(string path)
    {
        var files = Files();
        if (files.All(file => file.Name != "package.json"))
            throw new IOException("This build carries no VS Code extension (helpers/vscode).");

        if (Path.GetDirectoryName(path) is { Length: > 0 } folder) Directory.CreateDirectory(folder);

        var temp = path + ".tmp";
        using (var archive = ZipFile.Open(temp, ZipArchiveMode.Create))
        {
            Add(archive, "[Content_Types].xml", Encoding.UTF8.GetBytes(ContentTypes));
            Add(archive, "extension.vsixmanifest", Encoding.UTF8.GetBytes(Manifest()));
            foreach (var (name, content) in files) Add(archive, "extension/" + name, content);
        }

        File.Move(temp, path, true);
    }

    /// <summary>The manifest VS Code reads before it unpacks: the identity and the engine, as in package.json.</summary>
    public static string Manifest()
    {
        var dot = IdeHelpers.VsCodeExtensionId.IndexOf('.');
        var publisher = IdeHelpers.VsCodeExtensionId[..dot];
        var name = IdeHelpers.VsCodeExtensionId[(dot + 1)..];
        return $"""
                <?xml version="1.0" encoding="utf-8"?>
                <PackageManifest Version="2.0.0" xmlns="http://schemas.microsoft.com/developer/vsx-schema/2011" xmlns:d="http://schemas.microsoft.com/developer/vsx-schema-design/2011">
                  <Metadata>
                    <Identity Language="en-US" Id="{name}" Version="{IdeHelpers.Version}" Publisher="{publisher}" />
                    <DisplayName>Agents Tray Launcher</DisplayName>
                    <Description xml:space="preserve">Starts the agents of Agents Tray in this window's integrated terminal.</Description>
                    <Categories>Other</Categories>
                    <Properties>
                      <Property Id="Microsoft.VisualStudio.Code.Engine" Value="^1.85.0" />
                      <Property Id="Microsoft.VisualStudio.Code.ExtensionKind" Value="ui" />
                    </Properties>
                  </Metadata>
                  <Installation>
                    <InstallationTarget Id="Microsoft.VisualStudio.Code" />
                  </Installation>
                  <Dependencies />
                  <Assets>
                    <Asset Type="Microsoft.VisualStudio.Code.Manifest" Path="extension/package.json" Addressable="true" />
                  </Assets>
                </PackageManifest>
                """;
    }

    private static void Add(ZipArchive archive, string name, byte[] content)
    {
        using var stream = archive.CreateEntry(name, CompressionLevel.Optimal).Open();
        stream.Write(content);
    }

    private static byte[] Read(Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
