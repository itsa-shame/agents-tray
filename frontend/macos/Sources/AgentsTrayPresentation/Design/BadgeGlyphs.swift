import CoreGraphics

/// The menu-bar badge's digits as rounded strokes on a 4×6 grid ("9+" for ten and more): legible at small sizes
/// without a font, the same shapes as the other clients' tray icons.
public enum BadgeGlyphs {
    private static let gridWidth = 4.0
    private static let gridHeight = 6.0

    private static let glyphs: [Character: [[(Double, Double)]]] = [
        "0": [[(1, 0), (3, 0), (4, 1), (4, 5), (3, 6), (1, 6), (0, 5), (0, 1), (1, 0)]],
        "1": [[(0.8, 1.3), (2.4, 0), (2.4, 6)]],
        "2": [[(0, 1), (1, 0), (3, 0), (4, 1), (4, 2.2), (0, 6), (4, 6)]],
        "3": [[(0, 0), (4, 0), (1.8, 2.6), (3, 2.6), (4, 3.6), (4, 5), (3, 6), (1, 6), (0, 5)]],
        "4": [[(3, 6), (3, 0), (0, 4.2), (4, 4.2)]],
        "5": [[(4, 0), (0.3, 0), (0, 2.8), (3, 2.6), (4, 3.6), (4, 5), (3, 6), (0, 6)]],
        "6": [[(3.6, 0), (1.6, 0.4), (0, 2.6), (0, 5), (1, 6), (3, 6), (4, 5), (4, 3.6), (3, 2.6), (1, 2.6), (0, 3.4)]],
        "7": [[(0, 0), (4, 0), (1.4, 6)]],
        "8": [
            [(1, 0), (3, 0), (4, 0.9), (4, 1.9), (3, 2.8), (1, 2.8), (0, 1.9), (0, 0.9), (1, 0)],
            [(1, 2.8), (3, 2.8), (4, 3.8), (4, 5), (3, 6), (1, 6), (0, 5), (0, 3.8), (1, 2.8)]
        ],
        "9": [[(0.4, 6), (2.4, 5.6), (4, 3.4), (4, 1), (3, 0), (1, 0), (0, 1), (0, 2.4), (1, 3.4), (3, 3.4), (4, 2.6)]],
        "+": [[(0.4, 3), (3.6, 3)], [(2, 1.4), (2, 4.6)]]
    ]

    /// "9+" for ten sessions and more.
    public static func label(_ sessions: Int) -> String {
        sessions > 9 ? "9+" : String(sessions)
    }

    /// The label's strokes centred on a badge of `diameter` (y down), and the width to stroke them with.
    public static func strokes(_ label: String, center: CGPoint, diameter: Double) -> (path: CGPath, width: Double) {
        let height = diameter * (label.count > 1 ? 0.40 : 0.52)
        let unit = height / gridHeight
        let glyphWidth = gridWidth * unit
        let spacing = unit * 1.6
        let total = Double(label.count) * glyphWidth + Double(label.count - 1) * spacing
        var left = center.x - total / 2
        let top = center.y - height / 2
        let path = CGMutablePath()
        for glyph in label {
            for line in glyphs[glyph] ?? [] {
                let points = line.map { CGPoint(x: left + $0.0 * unit, y: top + $0.1 * unit) }
                path.addLines(between: points)
            }
            left += glyphWidth + spacing
        }
        return (path, max(1, unit * 1.16))
    }
}
