import AgentsToolkitProtocol
import Foundation

/// What a mapping does not synchronize (the C# Domain's FolderIgnores; decision 18): the own patterns proposed for a
/// folder without git, and the check a pattern must pass before the backend is asked. Patterns are Mutagen's
/// (gitignore-like: `/` first anchors at the folder, `/` last matches folders only, `*`, `**`, `!` first un-ignores).
public enum FolderIgnores {
    /// The own patterns proposed for a folder without git: build output and dependencies that differ per system,
    /// editors' and systems' own files, and secrets.
    public static let defaults = [
        "node_modules/", "bin/", "obj/", "target/", "build/", "dist/", "out/", ".gradle/", ".next/", ".cache/",
        "__pycache__/", "*.pyc", ".venv/", "venv/", ".idea/", ".vs/", "*.swp", ".DS_Store", "Thumbs.db", "desktop.ini",
        ".env", ".env.*"
    ]

    /// Longest pattern accepted.
    public static let maxLength = 1024

    /// A pattern Mutagen accepts (its own checks, as far as they can be made here): one line of a sane length, not
    /// empty, not `!` alone, not the folder itself (`/`), brackets closed.
    public static func isValid(_ pattern: String?) -> Bool {
        guard let pattern, !pattern.isEmpty, pattern.utf16.count <= maxLength, !TextChecks.hasControl(pattern),
              !pattern.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
        else { return false }
        let body = pattern.hasPrefix("!") ? String(pattern.dropFirst()) : pattern
        let trimmed = body.trimmingCharacters(in: CharacterSet(charactersIn: "/"))
        return !trimmed.isEmpty && trimmed != "." && balanced(body)
    }

    /// Every `[` and `{` closed (an escaped one does not count), as Mutagen's matcher requires.
    private static func balanced(_ pattern: String) -> Bool {
        var square = 0
        var curly = 0
        var escaped = false
        for character in pattern {
            if escaped {
                escaped = false
                continue
            }
            switch character {
            case "\\": escaped = true
            case "[": square += 1
            case "]" where square > 0: square -= 1
            case "{": curly += 1
            case "}" where curly > 0: curly -= 1
            default: break
            }
        }
        return square == 0 && curly == 0
    }
}
