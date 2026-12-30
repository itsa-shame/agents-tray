import Foundation
import Testing

@testable import AgentsToolkitProtocol

/// A server's setup, update and clean (machines.hostKey … machines.endSession, machines.progress, machines.changed) as
/// the C# backend writes them (Tests/Fixtures: its samples): FixtureTests round-trips every file, these check the values.
struct MachineSetupTests {
    @Test func aHostKeyOfferReadsItsKeyOrWhyNoneCame() throws {
        let offered = try read(HostKeyOffer.self, "HostKeyOffer.1.json")
        let refused = try read(HostKeyOffer.self, "HostKeyOffer.2.json")

        #expect(offered.address == "203.0.113.10")
        #expect(offered.port == 22)
        #expect(!offered.trusted)
        #expect(offered.keyType == "ssh-ed25519")
        #expect(offered.fingerprint == "SHA256:/DOAfOBSserLRdHechm4uAN+e4kxyOV8/6OD+UxRuwc")
        #expect(offered.failure == nil)
        #expect(refused.port == 2222)
        #expect(refused.keyType == nil)
        #expect(refused.fingerprint == nil)
        #expect(refused.failure?.reason == .unreachable)
        #expect(refused.failure?.step == nil)
    }

    @Test func aPublicKeyNamesItsPrivateKeyWhenThereIsOne() throws {
        let file = try read(PublicKeyFile.self, "PublicKeyFile.1.json")
        let inAgent = try read(PublicKeyFile.self, "PublicKeyFile.2.json")

        #expect(file.path == "/home/user/.ssh/id_ed25519.pub")
        #expect(file.type == "ssh-ed25519")
        #expect(file.identityFile == "/home/user/.ssh/id_ed25519")
        #expect(inAgent.comment == nil)
        #expect(inAgent.identityFile == nil)
    }

    @Test func aProbeReadsWhatItFound() throws {
        let ready = try read(MachineProbe.self, "MachineProbe.1.json")
        let refused = try read(MachineProbe.self, "MachineProbe.2.json")

        #expect(ready.session == "0123456789abcdef0123456789abcdef")
        #expect(ready.failure == nil)
        #expect(ready.architecture == .x64)
        #expect(ready.rootAccess == .sudoPassword)
        #expect(ready.freeMegabytes == 20_480)
        #expect(ready.systemd)
        #expect(ready.missingPackages == ["tmux", "bubblewrap"])
        #expect(ready.existing?.kind == .older)
        #expect(ready.existing?.build == "0.9.0+0123456789abcdef")
        #expect(ready.existing?.userCreated == true)
        #expect(ready.existing?.packagesAdded == ["tmux", "git", "libevent-core-2.1-7"])
        #expect(refused.session == nil)
        #expect(refused.failure?.reason == .notAllowed)
        #expect(refused.failure?.step == .probe)
        #expect(refused.cpu == "aarch64")
        #expect(refused.architecture == .arm64)
        #expect(refused.rootAccess == nil)
        #expect(!refused.systemd)
        #expect(refused.missingPackages.isEmpty)
        #expect(refused.existing == nil)
    }

    @Test func aRequestAndACleanReadAsTheFormFilledThem() throws {
        let request = try read(SetupRequest.self, "SetupRequest.1.json")
        let clean = try read(CleanData.self, "CleanData.1.json")
        let everything = try text(of: CleanData.everything)

        #expect(request.name == "Build server")
        #expect(request.publicKey == "/home/user/.ssh/id_ed25519.pub")
        #expect(request.agents == [.claude, .codex, .antigravity])
        #expect(!clean.signIns)
        #expect(clean.transcripts)
        #expect(clean.projects)
        #expect(!clean.isEverything)
        #expect(CleanData.everything.isEverything)
        #expect(!everything.contains("isEverything"))
    }

    @Test func aRunEndsWithTheMachineOrWhyItFailed() throws {
        let setUp = try read(MachineRunOutcome.self, "MachineRunOutcome.1.json")
        let cleaned = try read(MachineRunOutcome.self, "MachineRunOutcome.2.json")
        let failed = try read(MachineRunOutcome.self, "MachineRunOutcome.3.json")
        let written = try text(of: failed)

        #expect(setUp.succeeded)
        #expect(setUp.machine?.id == "build-server")
        #expect(setUp.machine?.knownBuild == "0.10.0+0123456789abcdef")
        #expect(setUp.keptPackages.isEmpty)
        #expect(cleaned.succeeded)
        #expect(cleaned.machine == nil)
        #expect(cleaned.keptPackages == ["libssl3"])
        #expect(!failed.succeeded)
        #expect(failed.failure?.reason == .stepFailed)
        #expect(failed.failure?.step == .packages)
        #expect(!written.contains("succeeded"))
    }

    @Test func progressNamesItsStepAndWhereItIs() throws {
        let running = try read(MachineProgress.self, "MachineProgress.1.json")
        let agent = try read(MachineProgress.self, "MachineProgress.2.json")
        let linger = try read(MachineProgress.self, "MachineProgress.3.json")
        let failed = try read(MachineProgress.self, "MachineProgress.4.json")

        #expect(running.run == "add-1")
        #expect(running.step == .packages)
        #expect(running.state == .running)
        #expect(running.output == "Setting up tmux (3.3a-3) ...")
        #expect(agent.step == .agent)
        #expect(agent.state == .done)
        #expect(agent.agent == .codex)
        #expect(linger.step == .linger)
        #expect(linger.state == .unavailable)
        #expect(linger.output == nil)
        #expect(failed.state == .failed)
        #expect(failed.failure?.reason == .buildMismatch)
        #expect(failed.failure?.step == .verify)
    }

    @Test func aChangeListsThisComputerFirst() throws {
        let change = try read(MachinesChange.self, "MachinesChange.1.json")

        #expect(change.machines.map(\.id) == [MachineIds.local, "build-server"])
        #expect(change.machines[0].isLocal)
        #expect(change.machines[1].endpoint?.user == "agents-toolkit")
    }

    /// The C# side reads a missing list as empty; so does this client, and it writes the list back.
    @Test func aMissingListReadsAsEmpty() throws {
        let decoder = WireJSON.decoder()
        let probe = try decoder.decode(MachineProbe.self, from: Data("{}".utf8))
        let install = try decoder.decode(ExistingInstall.self, from: Data(#"{"kind":"broken"}"#.utf8))
        let request = try decoder.decode(SetupRequest.self, from: Data(#"{"name":"Box","publicKey":"/k.pub"}"#.utf8))
        let outcome = try decoder.decode(MachineRunOutcome.self, from: Data("{}".utf8))
        let change = try decoder.decode(MachinesChange.self, from: Data("{}".utf8))
        let written = try text(of: outcome)

        #expect(probe.missingPackages.isEmpty)
        #expect(probe.freeMegabytes == 0)
        #expect(!probe.systemd)
        #expect(install.kind == .broken)
        #expect(install.packagesAdded.isEmpty)
        #expect(!install.userCreated)
        #expect(request.agents.isEmpty)
        #expect(outcome.keptPackages.isEmpty)
        #expect(outcome.succeeded)
        #expect(change.machines.isEmpty)
        #expect(written == #"{"keptPackages":[]}"#)
    }

    @Test func aSetupLoginNeverPrintsItsPassword() throws {
        let password = "correct horse battery staple"
        let login = try read(SetupLogin.self, "SetupLogin.2.json")
        let withoutPassword = try read(SetupLogin.self, "SetupLogin.3.json")
        let written = try text(of: login)
        var dumped = ""
        dump(login, to: &dumped)

        #expect(login.auth == .keyFile)
        #expect(login.identityFile == "/home/user/.ssh/id_ed25519")
        #expect(login.password == password)
        for printed in [String(describing: login), String(reflecting: login), dumped] {
            #expect(!printed.contains(password))
            #expect(printed.contains("(hidden)"))
        }
        #expect(written.contains(password))
        #expect(withoutPassword.auth == .sshConfig)
        #expect(withoutPassword.password == nil)
        #expect(String(describing: withoutPassword).contains("password: none"))
    }

    // A reason, step or state added after this client was built does not read, as with every enum of the protocol
    // (WireEnum): the value holding it is refused, and RemoteBackend logs such a notification and drops it.
    @Test func anEnumValueThisClientDoesNotKnowDoesNotRead() {
        let decoder = WireJSON.decoder()
        let failure = Data(#"{"reason":"someday","detail":"later"}"#.utf8)
        let progress = Data((#"{"jsonrpc":"2.0","method":"machines.progress","#
            + #""params":{"run":"add-1","step":"someday","state":"running"}}"#).utf8)

        #expect(throws: DecodingError.self) {
            _ = try decoder.decode(SetupFailure.self, from: failure)
        }
        #expect(throws: DecodingError.self) {
            _ = try BackendNotification.decode(method: BackendMethod.machinesProgress, line: progress, using: decoder)
        }
    }

    @Test func progressAndChangesAreNotifications() throws {
        let decoder = WireJSON.decoder()
        let progress = Data((#"{"jsonrpc":"2.0","method":"machines.progress","#
            + #""params":{"run":"add-1","step":"agent","state":"done","agent":"codex"}}"#).utf8)
        let change = Data((#"{"jsonrpc":"2.0","method":"machines.changed","#
            + #""params":{"machines":[{"id":"local","name":"box"}]}}"#).utf8)

        let first = try BackendNotification.decode(method: BackendMethod.machinesProgress, line: progress,
                                                   using: decoder)
        let second = try BackendNotification.decode(method: BackendMethod.machinesChanged, line: change,
                                                    using: decoder)

        guard case .machinesProgress(let step) = first, case .machinesChanged(let machines) = second else {
            Issue.record("not the machines' notifications: \(String(describing: first)), \(String(describing: second))")
            return
        }
        #expect(step == MachineProgress(run: "add-1", step: .agent, state: .done, agent: .codex))
        #expect(machines.machines == [Machine(id: MachineIds.local, name: "box")])
    }

    /// C#'s BackendProtocol: both ends spell every name the same.
    @Test(arguments: [
        (BackendMethod.machinesProgress, "machines.progress"),
        (BackendMethod.machinesChanged, "machines.changed"),
        (BackendMethod.machinesList, "machines.list"),
        (BackendMethod.machinesHostKey, "machines.hostKey"),
        (BackendMethod.machinesTrustHostKey, "machines.trustHostKey"),
        (BackendMethod.machinesPublicKeys, "machines.publicKeys"),
        (BackendMethod.machinesCreateKey, "machines.createKey"),
        (BackendMethod.machinesProbe, "machines.probe"),
        (BackendMethod.machinesSetUp, "machines.setUp"),
        (BackendMethod.machinesUpdate, "machines.update"),
        (BackendMethod.machinesClean, "machines.clean"),
        (BackendMethod.machinesRemove, "machines.remove"),
        (BackendMethod.machinesRename, "machines.rename"),
        (BackendMethod.machinesCancel, "machines.cancel"),
        (BackendMethod.machinesEndSession, "machines.endSession")
    ])
    func aMachinesMethodHasItsCSharpName(name: String, csharp: String) {
        #expect(name == csharp)
    }

    private func read<T: WireModel>(_ type: T.Type, _ name: String) throws -> T {
        try WireJSON.decoder().decode(T.self, from: Data(contentsOf: FixtureTests.folder.appendingPathComponent(name)))
    }

    private func text<T: WireModel>(of value: T) throws -> String {
        try String(decoding: WireJSON.encoder().encode(value), as: UTF8.self)
    }
}
