import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// What the screens say about a machine, a probe and an install there (the Windows client's MachineHelpersTests).
struct MachineHelpersTests {
    private static let now = MachineSamples.now
    private static let endpoint = SshEndpoint(address: "203.0.113.10", user: "agents-toolkit")

    private static func server(_ connection: MachineConnection?) -> Machine {
        Machine(id: "build-box", name: "build box", endpoint: endpoint, connection: connection)
    }

    @Test func thisComputerIsAlwaysAvailableAndHasNoStateOrProblem() {
        let local = Machine(id: MachineIds.local, name: "workstation")

        #expect(MachineStates.isAvailable(local))
        #expect(MachineStates.isAvailable(nil))
        #expect(MachineStates.stateText(local, .english) == "—")
        #expect(MachineStates.problemText(local, .english, zone: .gmt) == nil)
    }

    @Test func aServerIsAvailableOnlyWhileConnected() {
        #expect(MachineStates.isAvailable(Self.server(MachineConnection(state: .connected, since: Self.now))))
        #expect(!MachineStates.isAvailable(Self.server(MachineConnection(state: .connecting, since: Self.now))))
        #expect(!MachineStates.isAvailable(Self.server(nil)))
        #expect(MachineStates.stateText(Self.server(nil), .english) == "not checked yet")
        #expect(MachineStates.stateText(Self.server(MachineConnection(state: .connected, since: Self.now)), .russian)
            == "подключён")
    }

    @Test func anUnreachableServerSaysWhyWhatToDoAndWhenItIsTriedAgain() {
        let server = Self.server(MachineConnection(state: .unreachable, since: Self.now, problem: .unreachable,
                                                   retryAt: Self.now.addingTimeInterval(50)))

        #expect(MachineStates.problemText(server, .english, zone: .gmt)
            == "The server does not answer. Check that it runs and that this computer reaches its address and port. "
            + "(tries again at 12:00:50)")
        #expect(MachineStates.unavailableText(server, .english) == "build box is not connected: unreachable")
        #expect(MachineStates.problemText(Self.server(MachineConnection(state: .connecting, since: Self.now)),
                                          .english, zone: .gmt) == nil)
        #expect(MachineStates.level(server) == .critical)
    }

    @Test func aServerOfAnotherBuildNamesItAndAsksForAnUpdate() {
        let server = Self.server(MachineConnection(state: .needsUpdate, since: Self.now, build: "0.9.0+old"))

        #expect(MachineStates.needsUpdate(server))
        #expect(MachineStates.problemText(server, .english, zone: .gmt)
            == "The server part there is of another build (0.9.0+old). Update it.")
        #expect(MachineStates.level(server) == .caution)
    }

    @Test(arguments: [("203.0.113.10", 22, "agents-toolkit@203.0.113.10"),
                      ("server.example", 2222, "agents-toolkit@server.example:2222"),
                      ("2001:db8::1", 22, "agents-toolkit@[2001:db8::1]")])
    func theAddressReadsAsSshNamesIt(address: String, port: Int, text: String) {
        #expect(MachineStates.address(SshEndpoint(address: address, port: port, user: "agents-toolkit")) == text)
        #expect(MachineStates.address(nil) == "")
    }

    @Test func aProbeListsTheSystemRootSpaceAndWhatSetupInstalls() {
        let probe = MachineProbe(osName: "Ubuntu 26.04 LTS", cpu: "x86_64", rootAccess: .sudoPassword,
                                 freeMegabytes: 48_000, missingPackages: ["tmux", "bubblewrap"])

        let findings = ProbeFindings.of(probe, agents: [.claude, .codex], texts: .english)

        #expect(findings == [
            ProbeFinding(label: "System:", value: "Ubuntu 26.04 LTS (x86_64)"),
            ProbeFinding(label: "Administrator rights:", value: "sudo with the password"),
            ProbeFinding(label: "Free in /home:", value: "50.3 GB"),
            ProbeFinding(label: "Will install:",
                         value: "packages: tmux, bubblewrap; the tray's server part (account agents-toolkit); Claude, Codex")
        ])
    }

    @Test func whatAProbeCouldNotTellIsLeftOut() {
        #expect(ProbeFindings.systemText(MachineProbe(osId: "debian", osVersion: "12")) == "debian 12")
        #expect(ProbeFindings.systemText(MachineProbe(cpu: "aarch64")) == "aarch64")
        #expect(ProbeFindings.installText(MachineProbe(), agents: [], texts: .russian)
            == "серверная часть трея (учётная запись agents-toolkit)")
        #expect(ProbeFindings.of(MachineProbe(), agents: [], texts: .english).count == 1)
    }

    @Test(arguments: [(ExistingInstallKind.older, ExistingAction.updateInPlace), (.current, .setUpAgain),
                      (.incomplete, .setUpAgain), (.newer, .cleanOnly), (.foreign, .cleanOnly), (.broken, .cleanOnly)])
    func decision20UpdatesThisInstallsPartAndCleansTheRest(kind: ExistingInstallKind, action: ExistingAction) {
        #expect(ExistingInstallChoices.setUpAction(kind) == action)
    }

    @Test func onlyAPartFoundThroughASessionAsksForAChoice() {
        let existing = ExistingInstall(kind: .foreign)

        #expect(ExistingInstallChoices.asksForChoice(MachineProbe(session: "s", existing: existing)))
        #expect(!ExistingInstallChoices.asksForChoice(MachineProbe(existing: existing)))
        #expect(!ExistingInstallChoices.asksForChoice(MachineProbe(session: "s")))
    }

    @Test func aNewerPartNamesBothBuildsAndAnOlderOneItsOwn() {
        #expect(Texts.english.existingText(ExistingInstall(kind: .newer, build: "0.11.0+new"), thisBuild: "0.10.0+abc")
            == "It is of a newer build (0.11.0+new) than this tray (0.10.0+abc). Update this tray, or clean the server "
            + "to set it up with this build.")
        #expect(Texts.russian.existingText(ExistingInstall(kind: .older, build: "0.9.0+old"), thisBuild: "0.10.0+abc")
            .contains("(0.9.0+old)"))
    }

    @Test(arguments: ["build box", "  lab  ", String(repeating: "x", count: 40)])
    func aServersNameIsOneLineOfOneTo40(name: String) {
        #expect(Machine.checkedName(name) == name.trimmingCharacters(in: .whitespaces))
    }

    @Test(arguments: ["", "   ", "two\nlines", "tab\there", String(repeating: "x", count: 41)])
    func aNameThatDoesNotReadIsRefused(name: String) {
        #expect(Machine.checkedName(name) == nil)
    }

    @Test func addressesPortsAndLoginsAreCheckedAsSshReadsThem() {
        #expect(SshEndpoint.isAddress("203.0.113.10"))
        #expect(SshEndpoint.isAddress("[2001:db8::1%en0]"))
        #expect(!SshEndpoint.isAddress("-oProxyCommand=x"))
        #expect(!SshEndpoint.isAddress("host name"))
        #expect(!SshEndpoint.isAddress(""))
        #expect(SshEndpoint.isPort(22) && SshEndpoint.isPort(65535) && !SshEndpoint.isPort(0) && !SshEndpoint.isPort(70000))
        #expect(SshEndpoint.isUser("admin") && SshEndpoint.isUser("_svc.ops-1"))
        #expect(!SshEndpoint.isUser("") && !SshEndpoint.isUser("1admin") && !SshEndpoint.isUser("a b"))
        #expect(!SshEndpoint.isUser(String(repeating: "a", count: 33)))
    }
}
