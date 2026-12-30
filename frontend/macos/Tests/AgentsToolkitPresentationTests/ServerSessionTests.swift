import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A server's session in the tray's tmux: its line says when no terminal here shows it, and a click attaches one again,
/// or reaches the terminal that shows it through the backend.
struct ServerSessionTests {
    private static let launch = "0123456789abcdef0123456789abcdef"

    @Test func aDetachedServersSessionSaysSoAfterItsFolder() {
        let accounts = RemoteSamples.state().accounts
        let texts = Texts.english

        let row = CardRows.session(session(machineId: "build-server", detached: true), texts: texts, accounts: accounts,
                                   showAgent: false)

        #expect(row.detached)
        #expect(!row.isLocal)
        #expect(row.details == "\(texts.noContext) · \(texts.working) · p · Box · detached")
    }

    @Test func theDetachedMarkIsTranslated() {
        let accounts = RemoteSamples.state().accounts

        let row = CardRows.session(session(machineId: "build-server", detached: true), texts: .russian,
                                   accounts: accounts, showAgent: false)

        #expect(Texts.russian.detached == "отключена")
        #expect(row.details.hasSuffix(" · p · Box · отключена"))
        #expect(!row.details.contains("detached"))
    }

    @Test func anAttachedOrLocalSessionHasNoMark() {
        let accounts = RemoteSamples.state().accounts

        let attached = CardRows.session(session(machineId: "build-server", detached: nil), texts: .english,
                                        accounts: accounts, showAgent: false)
        let local = CardRows.session(session(machineId: nil, detached: nil), texts: .english, accounts: accounts,
                                     showAgent: false)

        #expect(!attached.detached)
        #expect(!local.detached)
        #expect(!attached.details.contains(Texts.english.detached))
        #expect(!local.details.contains(Texts.english.detached))
    }

    @Test func aClickOnADetachedServersSessionAttachesAndOnAnyOtherAsksTheBackend() {
        #expect(SessionFocusPlan.first(row(machineId: "build-server", detached: true)) == .attach)
        #expect(SessionFocusPlan.first(row(machineId: "build-server", detached: nil)) == .askBackend)
        #expect(SessionFocusPlan.first(row(machineId: nil, detached: nil)) == .askBackend)
    }

    @Test func aServersSessionIsBroughtForwardByTheBackendOrByTheLocalProcessItNames() {
        let server = row(machineId: "build-server", detached: nil)

        #expect(SessionFocusPlan.after(SessionFocusOutcome(handled: true), row: server) == .done)
        #expect(SessionFocusPlan.after(SessionFocusOutcome(handled: false, localPid: 52010), row: server)
            == .findTerminal(pid: 52010))
        #expect(SessionFocusPlan.after(SessionFocusOutcome(handled: false), row: server) == .nothing)
        #expect(SessionFocusPlan.after(nil, row: server) == .nothing)
    }

    @Test func thisComputersSessionIsLookedForByItsOwnProcessWhenItsRunnerDidNotBringItForward() {
        let local = row(machineId: nil, detached: nil)

        #expect(SessionFocusPlan.after(SessionFocusOutcome(handled: true, window: 7), row: local) == .done)
        #expect(SessionFocusPlan.after(SessionFocusOutcome(handled: false), row: local) == .findTerminal(pid: 41))
        #expect(SessionFocusPlan.after(nil, row: local) == .findTerminal(pid: 41))
    }

    @Test func aRunWithoutATerminalSaysSoLastAndOffersNoWindow() {
        let run = ActiveSession(pid: 7, sessionId: "r", title: "Review the cache", status: .busy, cwd: "/p", accountId: "main",
                                startedAt: Date(timeIntervalSince1970: 0), agent: .claude, headless: true)
        let row = CardRows.session(run, texts: .english, accounts: RemoteSamples.state().accounts, showAgent: false)

        #expect(row.details.hasSuffix(" · no terminal"))
        #expect(row.headless)
        #expect(!row.showFocus)
        #expect(row.canOpenFolder)
    }

    private func session(machineId: String?, detached: Bool?) -> ActiveSession {
        ActiveSession(pid: 41, sessionId: "s1", title: "Remote", status: .busy, cwd: "/home/agents-toolkit/p",
                      accountId: "main", startedAt: RemoteSamples.now, agent: .claude, machineId: machineId,
                      launch: machineId == nil ? nil : Self.launch, detached: detached)
    }

    private func row(machineId: String?, detached: Bool?) -> SessionRow {
        CardRows.session(session(machineId: machineId, detached: detached), texts: .english,
                         accounts: RemoteSamples.state().accounts, showAgent: false)
    }
}
