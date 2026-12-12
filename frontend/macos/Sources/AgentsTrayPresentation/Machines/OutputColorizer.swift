import Foundation

/// How a piece of a run's output is coloured (C#'s OutputKind): by what the line says, not by who printed it.
public enum OutputKind: Sendable, Equatable {
    /// Text as it is: the output's own colour.
    case plain
    /// Progress nobody needs to read (apt's Get:, Unpacking, Setting up…): faint.
    case quiet
    /// An error and the indented lines under it (apt's E:, Err: and its hashes).
    case error
    /// A warning, or an attempt that failed and is tried again.
    case warning
    /// What was installed, done, a success the tool reports.
    case success
    /// An address inside a line.
    case link
}

/// A piece of one output line and its colour.
public struct OutputSpan: Sendable, Equatable {
    public let text: String
    public let kind: OutputKind

    public init(_ text: String, _ kind: OutputKind) {
        self.text = text
        self.kind = kind
    }
}

/// Colours a run's output line by line (C#'s OutputColorizer): errors, warnings and successes by what the line says,
/// apt's and dpkg's progress faint, addresses as links. An indented line under an error or a warning is part of it
/// (apt's "Err:" with its "Hash Sum mismatch" and hashes). Lines come in order; `reset` starts a new text.
public struct OutputColorizer: Sendable {
    // apt (E:, Err:N), shells and tools (error:, fatal:, curl: (N)), check marks of failure, apt's hash mismatch.
    private static let errorLine = pattern(#"^(E:|Err:\d|(error|fatal|failed)\b|curl: \(\d+\)|[✗✘×])|Hash Sum mismatch"#)
    // apt (W:), warnings, an attempt that failed and is tried again (the setup's "apt-get failed (attempt 1)").
    private static let warningLine = pattern(#"^(W:|(warning|warn)\b)|\bfailed \(attempt \d+\)"#)
    // The setup's own "installed: …" and "done.", installers' "✔ … successfully installed".
    private static let successLine = pattern(#"^(installed:|done\.?$|[✔✓])|\bsuccessfully\b"#)
    // apt's and dpkg's progress, debconf's notes.
    private static let quietLine = pattern(
        #"^((Get|Hit|Ign):\d|Reading (package lists|state information|database)|\(Reading database|"#
            + #"Building dependency tree|Selecting previously unselected|Preparing to unpack|Unpacking |"#
            + #"Setting up |Processing triggers|Fetched |Need to get |After this operation|debconf: |"#
            + #"update-alternatives: |Created symlink |Updating certificates|Adding debian:|Running hooks)"#,
        caseInsensitive: false)
    private static let link = pattern(#"https?://[^\s'"<>)\]]+"#, caseInsensitive: false)

    private var block = OutputKind.plain

    public init() {}

    /// A new text: nothing above the next line.
    public mutating func reset() {
        block = .plain
    }

    /// The line's pieces with their colours, after the lines given before it.
    public mutating func next(_ line: String) -> [OutputSpan] {
        let indented = line.first?.isWhitespace ?? false
        let kind = indented && (block == .error || block == .warning) ? block : Self.kind(of: line)
        if !indented { block = kind }
        return kind == .quiet ? [OutputSpan(line, kind)] : Self.withLinks(line, kind)
    }

    /// What one line says, on its own.
    public static func kind(of line: String) -> OutputKind {
        let text = String(line.drop { $0.isWhitespace })
        if matches(errorLine, text) { return .error }
        if matches(warningLine, text) { return .warning }
        if matches(successLine, text) { return .success }
        return matches(quietLine, text) ? .quiet : .plain
    }

    private static func withLinks(_ line: String, _ kind: OutputKind) -> [OutputSpan] {
        let whole = NSRange(line.startIndex..., in: line)
        var spans: [OutputSpan] = []
        var at = line.startIndex
        for found in link.matches(in: line, range: whole) {
            guard let range = Range(found.range, in: line) else { continue }
            if range.lowerBound > at { spans.append(OutputSpan(String(line[at..<range.lowerBound]), kind)) }
            spans.append(OutputSpan(String(line[range]), .link))
            at = range.upperBound
        }
        if at < line.endIndex || spans.isEmpty { spans.append(OutputSpan(String(line[at...]), kind)) }
        return spans
    }

    private static func matches(_ regex: NSRegularExpression, _ text: String) -> Bool {
        regex.firstMatch(in: text, range: NSRange(text.startIndex..., in: text)) != nil
    }

    private static func pattern(_ source: String, caseInsensitive: Bool = true) -> NSRegularExpression {
        // The patterns are constants: a bad one is a programming error.
        // swiftlint:disable:next force_try
        try! NSRegularExpression(pattern: source, options: caseInsensitive ? [.caseInsensitive] : [])
    }
}
