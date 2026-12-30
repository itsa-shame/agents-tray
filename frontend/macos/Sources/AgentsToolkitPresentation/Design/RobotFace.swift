/// The faces the robot can make: its own, and the ones the menu-bar icon tells the agents' state with (the Windows
/// client's Design/RobotFace.cs, RobotEye.cs and RobotFaceShape.cs; the numbers are kept in step by hand).
public enum RobotFace: Sendable, CaseIterable {
    /// The app's mark, >_<.
    case mark
    /// -_-: nobody works, nobody asks.
    case neutral
    /// Wide eyes and an open mouth: an agent waits for the user.
    case surprised
    /// Open eyes at rest, between two rolls.
    case eyesDown
    case eyesLeft, eyesUpLeft, eyesUp, eyesUpRight, eyesRight

    /// The face's name for a test: the frames of the rolling eyes are one face.
    public var name: String {
        switch self {
        case .mark: "mark"
        case .neutral: "neutral"
        case .surprised: "surprised"
        default: "rolling"
        }
    }

    /// What the face cuts out of the head, in the mark's 16×16 grid (y down).
    public var shape: RobotFaceShape {
        switch self {
        case .mark:
            RobotFaceShape(strokes: [
                RobotStroke(from: (3.7, 8.2), to: (5.8, 9.8), width: 1.5), RobotStroke(from: (5.8, 9.8), to: (3.7, 11.4), width: 1.5),
                RobotStroke(from: (12.3, 8.2), to: (10.2, 9.8), width: 1.5),
                RobotStroke(from: (10.2, 9.8), to: (12.3, 11.4), width: 1.5),
                RobotStroke(from: (6.9, 12.9), to: (9.1, 12.9), width: 1.3)
            ])
        case .neutral:
            RobotFaceShape(strokes: [
                RobotStroke(from: (3.75, 10.5), to: (6.25, 10.5), width: 1.4),
                RobotStroke(from: (9.75, 10.5), to: (12.25, 10.5), width: 1.4),
                RobotStroke(from: (6.9, 13), to: (9.1, 13), width: 1.2)
            ])
        case .surprised:
            RobotFaceShape(eyes: [
                RobotEye(x: 5, y: 11, radius: 2.35, pupilHalf: 0.75), RobotEye(x: 11, y: 11, radius: 2.35, pupilHalf: 0.75),
                RobotEye(x: 8, y: 13.6, radius: 0.9)
            ])
        case .eyesDown: .looking(0, 0.5)
        case .eyesLeft: .looking(-1, 0.5)
        case .eyesUpLeft: .looking(-1, -0.5)
        case .eyesUp: .looking(0, -1.1)
        case .eyesUpRight: .looking(1, -0.5)
        case .eyesRight: .looking(1, 0.5)
        }
    }
}

/// A stroke with round ends.
public struct RobotStroke: Sendable {
    public let from: (x: Double, y: Double)
    public let to: (x: Double, y: Double)
    public let width: Double

    init(from: (Double, Double), to: (Double, Double), width: Double) {
        self.from = (from.0, from.1)
        self.to = (to.0, to.1)
        self.width = width
    }
}

/// A round hole with a square pupil left in it; `pupilHalf` 0: an empty hole (an open mouth).
public struct RobotEye: Sendable {
    /// The pupil's corner radius for half its side.
    public static let pupilCorner = 0.45

    public let x: Double
    public let y: Double
    public let radius: Double
    public var pupilX = 0.0
    public var pupilY = 0.0
    public var pupilHalf = 0.0
}

public struct RobotFaceShape: Sendable {
    public var strokes: [RobotStroke] = []
    public var eyes: [RobotEye] = []

    static func looking(_ x: Double, _ y: Double) -> RobotFaceShape {
        RobotFaceShape(eyes: [5.0, 11.0].map {
            RobotEye(x: $0, y: 11.5, radius: 2.4, pupilX: x, pupilY: y, pupilHalf: 1)
        })
    }
}
