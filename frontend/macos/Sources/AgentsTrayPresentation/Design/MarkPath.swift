import CoreGraphics
import Foundation

/// Path data of the four absolute commands the generated marks use (M, L, C, Z) as a CGPath, scaled from its design
/// box into a square of `size` points (y down, as the design grid).
public enum MarkPath {
    public static func path(_ data: String, designSize: Double, size: Double) -> CGPath {
        let scale = size / designSize
        let path = CGMutablePath()
        var tokens = data.split(separator: " ").makeIterator()
        var command: Character = "M"

        func number() -> Double? { tokens.next().flatMap { Double($0) } }
        func point() -> CGPoint? {
            guard let x = number(), let y = number() else { return nil }
            return CGPoint(x: x * scale, y: y * scale)
        }

        while true {
            guard let token = tokens.next() else { break }
            if let letter = token.first, token.count == 1, letter.isLetter {
                command = letter
                if command == "Z" { path.closeSubpath() }
                continue
            }
            // A number after a command letter: the command's first value; read the rest after it.
            guard let first = Double(token), let second = number() else { break }
            let start = CGPoint(x: first * scale, y: second * scale)
            switch command {
            case "M": path.move(to: start)
            case "L": path.addLine(to: start)
            case "C":
                guard let control2 = point(), let end = point() else { return path }
                path.addCurve(to: end, control1: start, control2: control2)
            default: return path
            }
        }
        return path
    }
}
