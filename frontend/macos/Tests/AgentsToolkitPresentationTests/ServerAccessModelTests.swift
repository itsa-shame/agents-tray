import AgentsToolkitProtocol
import Testing

@testable import AgentsToolkitPresentation

/// The question before an agent starts on a server (docs/server-access/PLAN.md): what is offered, ticked, answered.
@MainActor
struct ServerAccessModelTests {
    private static func offer(guides: Int = 4, memory: Bool = true,
                              last: ServerAccessAnswer = ServerAccessAnswer()) -> ServerAccessOffer {
        ServerAccessOffer(machineId: "build-box",
                          servers: [OfferedServer(name: "docs", hasSecrets: false),
                                    OfferedServer(name: "tracker", hasSecrets: true)],
                          guides: guides, memory: memory, agentSessions: true, last: last)
    }

    @Test func nothingIsTickedAtFirstAndAServerWithAKeySaysSo() {
        let model = ServerAccessModel(offer: Self.offer(), machineName: "build box", texts: .english)

        #expect(model.title == "What build box may have")
        #expect(model.servers.map(\.detail) == ["", Texts.english.accessSecret])
        #expect(model.others.map(\.id) == ["access-guides", "access-memory", "access-sessions"])
        #expect(model.others[0].text == "Skills, rules and subagents: 4")
        #expect(model.answer() == ServerAccessAnswer())
    }

    @Test func theLastAnswerIsTickedAndAChangeGoesIntoTheNewOne() {
        let last = ServerAccessAnswer(servers: ["docs"], guides: true)
        let model = ServerAccessModel(offer: Self.offer(last: last), machineName: "build box", texts: .english)
        var given: ServerAccessAnswer?
        model.onConfirmed = { given = $0 }

        model.toggle("access-server:tracker")
        model.toggle("access-guides")
        model.toggle("access-memory")
        model.confirm()

        #expect(given == ServerAccessAnswer(servers: ["docs", "tracker"], memory: true))
    }

    @Test func whatThisComputerHasNotOnIsNotOffered() {
        let model = ServerAccessModel(offer: Self.offer(guides: 0, memory: false), machineName: "build box",
                                      texts: .english)

        #expect(model.others.map(\.id) == ["access-sessions"])
    }
}
