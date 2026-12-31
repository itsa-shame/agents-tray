import Foundation

/// The part of Markdown that agents write in their notes, read into blocks to be shown (the Windows client's
/// Common/Text/Markdown.cs): headings, paragraphs, lists with check boxes, quotes, fenced code, tables, rules; bold,
/// italic, code and links, the wiki's `[[page]]` among them. Anything else, HTML included, stays the text it is: nothing
/// of a page is lost or run.
public enum Markdown {
    public enum BlockKind: Sendable {
        case paragraph
        case heading
        case listItem
        case quote
        /// Lines shown as they are, in the fixed-width font: a fenced block, or a table with its columns lined up.
        case code
        case rule
    }

    /// A stretch of a line in one look.
    public struct Inline: Equatable, Sendable {
        public var text: String
        public var isBold = false
        public var isItalic = false
        public var isCode = false
        /// Where a link leads; nil for text that is none.
        public var url: String?

        public init(_ text: String, isBold: Bool = false, isItalic: Bool = false, isCode: Bool = false,
                    url: String? = nil) {
            self.text = text
            self.isBold = isBold
            self.isItalic = isItalic
            self.isCode = isCode
            self.url = url
        }
    }

    public struct Block: Equatable, Sendable {
        public let kind: BlockKind
        public var inlines: [Inline] = []
        /// A heading's level from 1; a list item's depth from 0.
        public var level = 0
        /// What stands before a list item: "•", "1.", "☐", "☑".
        public var marker = ""

        public var text: String { inlines.map(\.text).joined() }
    }

    /// How many spaces make a list item one deeper.
    private static let indent = 2
    private static let maxDepth = 6

    public static func parse(_ text: String) -> [Block] {
        let lines = text.replacingOccurrences(of: "\r\n", with: "\n").replacingOccurrences(of: "\r", with: "\n")
            .components(separatedBy: "\n")
        var blocks: [Block] = []
        var at = 0
        while at < lines.count {
            let line = lines[at]
            if line.allSatisfy(\.isWhitespace) {
                at += 1
            } else if let mark = fence(line) {
                blocks.append(fenced(lines, &at, mark))
            } else if isTable(lines, at) {
                blocks.append(table(lines, &at))
            } else if var block = single(line) {
                at += 1
                // A list item or a quote goes on in the lines under it.
                if block.kind == .listItem || block.kind == .quote {
                    block.inlines = inlines(block.text + continued(lines, &at))
                }
                blocks.append(block)
            } else {
                at += 1
                let more = continued(lines, &at)
                blocks.append(Block(kind: .paragraph, inlines: inlines(trimmed(line) + more)))
            }
        }
        return blocks
    }

    /// The line's stretches by their look.
    public static func inlines(_ text: String) -> [Inline] {
        read(text, bold: false, italic: false)
    }

    private static func read(_ text: String, bold: Bool, italic: Bool) -> [Inline] {
        var into: [Inline] = []
        let source = text as NSString
        var from = 0
        func plain(_ range: NSRange) {
            if range.length > 0 { into.append(Inline(source.substring(with: range), isBold: bold, isItalic: italic)) }
        }
        for match in Pattern.look.matches(in: text, range: NSRange(location: 0, length: source.length)) {
            plain(NSRange(location: from, length: match.range.location - from))
            from = match.range.location + match.range.length
            func group(_ name: String) -> String? {
                let range = match.range(withName: name)
                return range.location == NSNotFound ? nil : source.substring(with: range)
            }
            if let code = group("code") {
                into.append(Inline(code, isBold: bold, isItalic: italic, isCode: true))
            } else if let wiki = group("wiki") {
                into.append(Inline(wiki, isBold: bold, isItalic: true))
            } else if let url = group("url") {
                into.append(Inline(group("label") ?? url, isBold: bold, isItalic: italic, url: safe(url)))
            } else if let bare = group("bare") {
                into.append(Inline(bare, isBold: bold, isItalic: italic, url: safe(bare)))
            } else if let strong = group("bold") ?? group("strong") {
                into += read(strong, bold: true, italic: italic)
            } else if let slanted = group("italic") ?? group("slanted") {
                into += read(slanted, bold: bold, italic: true)
            }
        }
        plain(NSRange(location: from, length: source.length - from))
        return into
    }

    /// The address when it is a web page's; a link to anything else is shown and leads nowhere.
    private static func safe(_ url: String) -> String? {
        guard let parts = URLComponents(string: url), let scheme = parts.scheme, ["http", "https"].contains(scheme),
              parts.host?.isEmpty == false
        else { return nil }
        return url
    }

    /// A block a line starts by itself; nil for a paragraph's line.
    private static func single(_ line: String) -> Block? {
        if let heading = Pattern.heading.groups(line, ["marks", "text"]) {
            return Block(kind: .heading, inlines: inlines(heading["text"] ?? ""), level: heading["marks"]?.count ?? 1)
        }
        if Pattern.rule.groups(line, []) != nil { return Block(kind: .rule) }
        if let quote = Pattern.quote.groups(line, ["text"]) {
            return Block(kind: .quote, inlines: [Inline(quote["text"] ?? "")])
        }
        guard let item = Pattern.item.groups(line, ["indent", "mark", "box", "text"]), let mark = item["mark"] else {
            return nil
        }
        let marker = item["box"].map { $0 == " " ? "☐" : "☑" } ?? (mark.first?.isNumber == true ? mark : "•")
        let depth = (item["indent"] ?? "").replacingOccurrences(of: "\t", with: "  ").count / indent
        return Block(kind: .listItem, inlines: [Inline(item["text"] ?? "")], level: min(depth, maxDepth), marker: marker)
    }

    /// The lines that belong to the block above: up to an empty one or one that starts a block.
    private static func continued(_ lines: [String], _ at: inout Int) -> String {
        var more = ""
        while at < lines.count, !lines[at].allSatisfy(\.isWhitespace), fence(lines[at]) == nil, !isTable(lines, at),
              single(lines[at]) == nil
        {
            more += " " + trimmed(lines[at])
            at += 1
        }
        return more
    }

    private static func fence(_ line: String) -> String? {
        ["```", "~~~"].first { trimmed(line).hasPrefix($0) }
    }

    private static func fenced(_ lines: [String], _ at: inout Int, _ mark: String) -> Block {
        at += 1
        let start = at
        // One that never closes holds the rest of the text.
        while at < lines.count, !trimmed(lines[at]).hasPrefix(mark) { at += 1 }
        let code = Array(lines[start..<at])
        at += 1
        return self.code(code)
    }

    private static func isTable(_ lines: [String], _ at: Int) -> Bool {
        lines[at].contains("|") && at + 1 < lines.count && lines[at + 1].contains("|")
            && Pattern.tableLine.groups(lines[at + 1], []) != nil
    }

    /// A table as fixed-width lines with its columns lined up; the line under its header stays.
    private static func table(_ lines: [String], _ at: inout Int) -> Block {
        var rows = [cells(lines[at])]
        at += 2
        while at < lines.count, lines[at].contains("|") {
            rows.append(cells(lines[at]))
            at += 1
        }
        let widths = (0..<(rows.map(\.count).max() ?? 0)).map { column in
            rows.map { column < $0.count ? $0[column].count : 0 }.max() ?? 0
        }
        var shown = rows.map { row in
            let line = zip(row, widths).map { cell, width in cell + String(repeating: " ", count: width - cell.count) }
                .joined(separator: "  ")
            return String(line.reversed().drop { $0 == " " }.reversed())
        }
        shown.insert(widths.map { String(repeating: "─", count: max(1, $0)) }.joined(separator: "  "), at: 1)
        return code(shown)
    }

    /// The words of a table's cells: bold and code have no look in the fixed-width lines.
    private static func cells(_ line: String) -> [String] {
        trimmed(line).trimmingCharacters(in: CharacterSet(charactersIn: "|")).components(separatedBy: "|")
            .map { inlines(trimmed($0)).map(\.text).joined() }
    }

    private static func code(_ lines: [String]) -> Block {
        Block(kind: .code, inlines: [Inline(lines.joined(separator: "\n"), isCode: true)])
    }

    private static func trimmed(_ text: String) -> String {
        text.trimmingCharacters(in: .whitespaces)
    }
}

/// The marks' patterns. NSRegularExpression is safe to share: it does not change once made.
private struct Pattern: @unchecked Sendable {
    static let heading = Pattern(#"^ {0,3}(?<marks>#{1,6})\s+(?<text>.*?)\s*#*\s*$"#)
    static let rule = Pattern(#"^ {0,3}(?:-(?:\s*-){2,}|\*(?:\s*\*){2,}|_(?:\s*_){2,})\s*$"#)
    static let quote = Pattern(#"^\s*>\s?(?<text>.*)$"#)
    static let item = Pattern(
        #"^(?<indent>[ \t]*)(?<mark>[-*+]|[0-9]{1,4}[.)])\s+(?:\[(?<box>[ xX])\]\s+)?(?<text>.*)$"#)
    static let tableLine = Pattern(#"^[\s|:\-]*-[\s|:\-]*$"#)
    /// Code first, so nothing inside it is read; an underscore marks only at a word's edge (snake_case stays).
    static let look = Pattern([
        #"`(?<code>[^`]+)`"#,
        #"\[\[(?<wiki>[^\[\]]+)\]\]"#,
        #"!?\[(?<label>[^\[\]]+)\]\((?<url>[^()\s]+)\)"#,
        #"(?<bare>https?://[^\s<>()\[\]`*]+[^\s<>()\[\]`*.,;:!?])"#,
        #"\*\*(?<bold>[^\s*](?:.*?[^\s])?)\*\*"#,
        #"(?<!\w)__(?<strong>[^\s_](?:.*?[^\s])?)__(?!\w)"#,
        #"(?<![\w*])\*(?<italic>[^\s*](?:[^*]*[^\s*])?)\*(?![\w*])"#,
        #"(?<!\w)_(?<slanted>[^\s_](?:[^_]*[^\s_])?)_(?!\w)"#,
    ].joined(separator: "|"))

    private let expression: NSRegularExpression

    private init(_ pattern: String) {
        do {
            expression = try NSRegularExpression(pattern: pattern)
        } catch {
            preconditionFailure("a pattern of the Markdown reader is wrong: \(error)")
        }
    }

    func matches(in text: String, range: NSRange) -> [NSTextCheckingResult] {
        expression.matches(in: text, range: range)
    }

    /// The named groups of the line's match; nil when it does not match.
    func groups(_ line: String, _ names: [String]) -> [String: String]? {
        let source = line as NSString
        guard let match = expression.firstMatch(in: line, range: NSRange(location: 0, length: source.length)) else {
            return nil
        }
        var found: [String: String] = [:]
        for name in names {
            let range = match.range(withName: name)
            if range.location != NSNotFound { found[name] = source.substring(with: range) }
        }
        return found
    }
}
