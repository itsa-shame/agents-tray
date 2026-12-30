import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The card's measures: 380 wide, spacings on the golden scale 4 · 6 · 10 · 16 · 26 (every text starts and every button
/// ends 16 from each edge), system type and colours, so the card follows the Mac's appearance and accent.
enum CardStyle {
    static let width: CGFloat = 380
    static let edge: CGFloat = 16
    static let gap: CGFloat = 10
    static let small: CGFloat = 6
    static let tiny: CGFloat = 4
    static let section: CGFloat = 26
    static let tile: CGFloat = 76
    static let rings: CGFloat = 48
    static let mark: CGFloat = 22
    static let ringWidth: CGFloat = 3
    static let meterHeight: CGFloat = 4

    static let title = Font.system(size: 13, weight: .semibold)
    static let body = Font.system(size: 13)
    static let caption = Font.system(size: 11)
    static let strong = Font.system(size: 11, weight: .semibold)

    static func color(_ level: LimitLevel) -> Color {
        switch level {
        case .normal: .accentColor
        case .caution: .orange
        case .critical: .red
        }
    }

    /// A tile's background disc: the colour at a partial opacity, nothing for none.
    static func tint(_ color: TileColor) -> Color? {
        let base: Color? = switch color {
        case .red: .red
        case .orange: .orange
        case .yellow: .yellow
        case .green: .green
        case .teal: .teal
        case .blue: .blue
        case .purple: .purple
        case .pink: .pink
        case .gray: .gray
        default: nil
        }
        return base?.opacity(0.32)
    }

    /// A session's state dot: working in the accent, waiting for an approval in yellow, idle grey.
    static func status(_ row: SessionRow) -> Color {
        row.working ? .accentColor : row.waiting ? .yellow : .secondary
    }
}
