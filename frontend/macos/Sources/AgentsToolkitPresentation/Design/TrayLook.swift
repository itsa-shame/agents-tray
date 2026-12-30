/// What the menu-bar icon tells: the sessions it counts, and the face and the lamp that follow from them tick by tick
/// (the Windows client's Design/TrayIconState.cs and TrayAnimation.cs). A waiting agent comes first: a surprised face
/// under a pulsing lamp; a working one rolls the eyes once in two seconds; otherwise nothing moves.
public struct TrayLook: Sendable, Equatable {
    /// Seconds between two frames.
    public static let tick = 0.15

    private static let waitingLamp = 0.2
    private static let finishedLamp = 0.18
    private static let roll: [RobotFace] = Array(repeating: .eyesDown, count: 7)
        + [.eyesLeft, .eyesUpLeft, .eyesUp, .eyesUpRight, .eyesRight, .eyesRight]
    private static let pulse = [0.165, 0.165, 0.18, 0.195, 0.21, 0.21, 0.21, 0.21, 0.195, 0.18, 0.165, 0.165]

    public let sessions: Int
    public let working: Int
    /// The sessions that wait for the user's answer.
    public let waiting: Int
    /// The sessions whose turn ended since the user last looked.
    public let finished: Int
    public private(set) var face = RobotFace.mark
    /// The radius of the lamp on the left antenna in shares of the icon's side; 0 = no lamp.
    public private(set) var lamp = 0.0

    public init(sessions: Int, working: Int = 0, waiting: Int = 0, finished: Int = 0) {
        self.sessions = sessions
        self.working = working
        self.waiting = waiting
        self.finished = finished
    }

    /// Whether the icon changes from tick to tick.
    public var moves: Bool { waiting > 0 || working > 0 }

    /// The lamp's colour for a test; nil without a lamp.
    public var lampName: String? { lamp <= 0 ? nil : waiting > 0 ? "yellow" : "green" }

    /// The icon at a tick (0, 1, 2…).
    public func at(_ tick: Int) -> TrayLook {
        var look = still
        if waiting > 0 {
            look.lamp = Self.pulse[tick % Self.pulse.count]
        } else if working > 0 {
            look.face = Self.roll[tick % Self.roll.count]
        }
        return look
    }

    /// The icon without motion: idle agents, or a desktop with "Reduce motion" on.
    public var still: TrayLook {
        var look = self
        look.face = sessions == 0 ? .mark : waiting > 0 ? .surprised : working > 0 ? .eyesDown : .neutral
        look.lamp = waiting > 0 ? Self.waitingLamp : finished > 0 ? Self.finishedLamp : 0
        return look
    }
}
