import AgentsToolkitProtocol

/// Recent with pinned sessions: the pins first, in pin order (fresh data when the pin is among the newest, else what the
/// pin remembers; a pin that runs now is left out while it runs), then the newest others in the places left. A session
/// is its machine's: a server's session id is matched on that server only.
public enum RecentList {
    public static func compose(_ recent: [RecentSession], pins: [PinnedSession], runningIds: Set<String>, count: Int)
        -> [(session: RecentSession, pinned: Bool)]
    {
        let pinned = pins.filter { !runningIds.contains($0.id) }
            .map { pin in
                (session: recent.first { $0.sessionId == pin.id && SubscriptionKeys.sameMachine($0.machineId, pin.machineId) }
                    ?? RecentSession.from(pin), pinned: true)
            }
        let others = recent.filter { !pins.contains(machineId: $0.machineId, id: $0.sessionId) }
            .prefix(max(0, count - pinned.count))
            .map { (session: $0, pinned: false) }
        return pinned + others
    }
}
