using AgentsTray.SwiftGen;

// swift-gen [repository root]: writes the Swift client's generated files (Generator.Files) under the root, by default
// the folder above the current one that holds frontend/macos; files it no longer makes are deleted.
try
{
    var root = args.Length > 0 ? Path.GetFullPath(args[0]) : RepositoryRoot();
    var files = Generator.Files(root);
    var changed = OutputFolder.Write(root, files);
    Console.WriteLine($"swift-gen: {files.Count} files under {root} ({changed} changed)");
    return 0;
}
catch (Exception error) when (error is InvalidOperationException or IOException or UnauthorizedAccessException
                                  or System.Xml.XmlException)
{
    Console.Error.WriteLine("swift-gen: " + error.Message);
    return 1;
}

static string RepositoryRoot()
{
    for (var folder = new DirectoryInfo(Environment.CurrentDirectory); folder is not null; folder = folder.Parent)
        if (Directory.Exists(Path.Combine(folder.FullName, "frontend", "macos")))
            return folder.FullName;

    throw new InvalidOperationException("no frontend/macos above the current folder; name the repository's root.");
}
