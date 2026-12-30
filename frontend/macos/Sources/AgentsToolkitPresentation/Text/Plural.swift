import AgentsToolkitProtocol

/// Plural forms: English has one and many (1 session, 2 sessions), Russian also few (1 сессия, 2 сессии, 5 сессий).
public enum Plural {
    public static func pick(_ language: Language, _ count: Int, one: String, few: String, many: String) -> String {
        language == .ru ? russian(count, one: one, few: few, many: many) : abs(count) == 1 ? one : many
    }

    /// 1 сессия, 2 сессии, 5 сессий, 11 сессий, 21 сессия.
    public static func russian(_ count: Int, one: String, few: String, many: String) -> String {
        let lastTwo = abs(count) % 100
        let last = abs(count) % 10
        if last == 1 && lastTwo != 11 { return one }
        return (2...4).contains(last) && !(12...14).contains(lastTwo) ? few : many
    }
}
