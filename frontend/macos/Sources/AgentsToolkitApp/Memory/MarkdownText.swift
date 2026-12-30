import AgentsToolkitPresentation
import SwiftUI

/// A Markdown text as a person reads it (Presentation's Markdown; the Windows client's MarkdownView): a selectable text
/// per block. A web link opens in the browser; nothing else in a page leads anywhere.
struct MarkdownText: View {
    private static let listIndent: CGFloat = 18
    /// A heading's size over the body's, from the first level down.
    private static let headingGrowth: [CGFloat] = [8, 5, 2, 1, 0, 0]
    private static let bodySize = NSFont.preferredFont(forTextStyle: .body).pointSize

    let blocks: [Markdown.Block]

    var body: some View {
        LazyVStack(alignment: .leading, spacing: 8) {
            ForEach(Array(blocks.enumerated()), id: \.offset) { _, block in view(of: block) }
        }
        .textSelection(.enabled)
    }

    @ViewBuilder private func view(of block: Markdown.Block) -> some View {
        switch block.kind {
        case .heading:
            Text(Self.styled(block.inlines))
                .font(.system(size: Self.bodySize + Self.headingGrowth[min(max(block.level, 1), 6) - 1], weight: .semibold))
                .padding(.top, 4)
        case .listItem:
            HStack(alignment: .firstTextBaseline, spacing: 6) {
                Text(block.marker).foregroundStyle(.secondary)
                Text(Self.styled(block.inlines))
            }
            .padding(.leading, Self.listIndent * CGFloat(block.level) + 4)
        case .quote:
            Text(Self.styled(block.inlines)).foregroundStyle(.secondary).padding(.leading, Self.listIndent)
        case .code:
            ScrollView(.horizontal) {
                Text(block.text).font(.system(.callout, design: .monospaced)).fixedSize()
            }
            .padding(.leading, Self.listIndent / 2)
        case .rule:
            Divider()
        case .paragraph:
            Text(Self.styled(block.inlines))
        }
    }

    private static func styled(_ inlines: [Markdown.Inline]) -> AttributedString {
        inlines.reduce(into: AttributedString()) { whole, inline in
            var part = AttributedString(inline.text)
            var intent: InlinePresentationIntent = []
            if inline.isBold { intent.insert(.stronglyEmphasized) }
            if inline.isItalic { intent.insert(.emphasized) }
            if inline.isCode { intent.insert(.code) }
            if !intent.isEmpty { part.inlinePresentationIntent = intent }
            if let url = inline.url { part.link = URL(string: url) }
            whole += part
        }
    }
}
