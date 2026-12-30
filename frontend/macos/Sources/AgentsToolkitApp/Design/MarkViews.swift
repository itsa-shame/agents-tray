import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A generated mark (absolute M L C Z path data) fitted into the view's square.
struct MarkShape: Shape {
    let data: String
    let designSize: Double

    func path(in rect: CGRect) -> Path {
        let side = min(rect.width, rect.height)
        let path = Path(MarkPath.path(data, designSize: designSize, size: side))
        return path.offsetBy(dx: rect.midX - side / 2, dy: rect.midY - side / 2)
    }
}

/// The app's robot head.
struct RobotMarkView: View {
    var size: CGFloat = 16

    var body: some View {
        MarkShape(data: Marks.robot, designSize: Marks.robotSize)
            .fill(Color.accentColor)
            .frame(width: size, height: size)
    }
}

/// An agent's mark: Claude's in its own colour, Codex's and Antigravity's in the text colour.
struct AgentMarkView: View {
    let agent: AgentKind
    var size: CGFloat = CardStyle.mark

    var body: some View {
        let mark = Marks.agent(agent)
        let color = mark.brand.map { Color(red: Double($0.red) / 255, green: Double($0.green) / 255, blue: Double($0.blue) / 255) }
        MarkShape(data: mark.path, designSize: Marks.agentSize)
            .fill(color ?? .primary)
            .frame(width: size, height: size)
    }
}

/// Two limit rings around a mark: outer the 5-hour window, inner the weekly (else monthly) one; the track under them,
/// the fill clockwise from the top in the level's colour, round caps; a tile's background disc under the inner ring.
struct LimitRings: View {
    let outer: LimitRow?
    let inner: LimitRow?
    var tint: Color?
    var size: CGFloat = CardStyle.rings

    var body: some View {
        let width = size < 40 ? 2.0 : CardStyle.ringWidth
        let gap = size < 40 ? 1.0 : 2.0
        ZStack {
            if let tint { Circle().fill(tint).padding(width / 2) }
            ring(outer, inset: width / 2, width: width)
            ring(inner, inset: width * 1.5 + gap, width: width)
        }
        .frame(width: size, height: size)
    }

    private func ring(_ limit: LimitRow?, inset: CGFloat, width: CGFloat) -> some View {
        ZStack {
            Circle().inset(by: inset).stroke(Color.secondary.opacity(0.25), lineWidth: width)
            if let limit, limit.percent > 0 {
                Circle().inset(by: inset)
                    .trim(from: 0, to: limit.percent / 100)
                    .stroke(CardStyle.color(limit.level), style: StrokeStyle(lineWidth: width, lineCap: .round))
                    .rotationEffect(.degrees(-90))
            }
        }
    }
}

/// A thin bar: a session's context fill.
struct Meter: View {
    let fraction: Double
    let color: Color

    var body: some View {
        GeometryReader { geometry in
            ZStack(alignment: .leading) {
                Capsule().fill(Color.secondary.opacity(0.25))
                Capsule().fill(color).frame(width: geometry.size.width * min(max(fraction, 0), 1))
            }
        }
        .frame(height: CardStyle.meterHeight)
    }
}
