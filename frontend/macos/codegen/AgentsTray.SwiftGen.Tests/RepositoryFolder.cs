namespace AgentsTray.SwiftGen.Tests;

/// <summary>The repository's root, found from the test's output folder up (the folder that has frontend/macos).</summary>
internal static class RepositoryFolder
{
    public static string Root { get; } = Find();

    public static string MacClient => Path.Combine(Root, "frontend", "macos");

    private static string Find()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
            if (File.Exists(Path.Combine(folder.FullName, "frontend", "macos", "Package.swift")))
                return folder.FullName;

        throw new InvalidOperationException("No frontend/macos/Package.swift above " + AppContext.BaseDirectory);
    }
}
