import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit

/// The machines' screens' calls (docs/remote-agents/ui.md): adding, updating, cleaning, renaming and removing a server
/// over the backend's `machines.*`, the key file picker, the windows. The setup login's password passes through
/// `probe` only and is never logged (SetupLogin's own description leaves it out). The Windows client's
/// AgentActions.Machines.
extension AppActions: MachinesActions {
    /// The local backend's build: what an update puts on a server (the server part ships with it, decision 23).
    var thisBuild: String { backend.build ?? AppBuild.build ?? "?" }

    func hostKey(address: String, port: Int) async throws -> HostKeyOffer {
        try await backend.api.machines.hostKey(address: address, port: port)
    }

    func trustHostKey(address: String, port: Int, fingerprint: String) async throws -> HostKeyOffer {
        try await backend.api.machines.trustHostKey(address: address, port: port, fingerprint: fingerprint)
    }

    func publicKeys() async throws -> [PublicKeyFile] {
        try await backend.api.machines.publicKeys()
    }

    func createKey() async throws -> PublicKeyFile {
        try await backend.api.machines.createKey()
    }

    func probe(_ login: SetupLogin) async throws -> MachineProbe {
        ClientLog.shared.information("machines: probe \(login)")
        return try await backend.api.machines.probe(login: login)
    }

    func setUp(run: String, session: String, request: SetupRequest) async throws -> MachineRunOutcome {
        ClientLog.shared.information("machines: set up \(request.name) (\(run))")
        return try await backend.api.machines.setUp(run: run, session: session, request: request)
    }

    func update(run: String, machineId: String) async throws -> MachineRunOutcome {
        ClientLog.shared.information("machines: update \(machineId) (\(run))")
        return try await backend.api.machines.update(run: run, machineId: machineId)
    }

    func clean(run: String, machineId: String?, session: String?, data: CleanData) async throws -> MachineRunOutcome {
        ClientLog.shared.information("machines: clean \(machineId ?? "through a setup session") (\(run), sign-ins "
            + "\(data.signIns), transcripts \(data.transcripts), projects \(data.projects))")
        return try await backend.api.machines.clean(run: run, machineId: machineId, session: session, data: data)
    }

    func cancel(run: String) async -> Bool {
        do {
            return try await backend.api.machines.cancel(run: run)
        } catch {
            ClientLog.shared.error("machines: could not cancel the run \(run): \(error.localizedDescription)")
            return false
        }
    }

    func endSession(_ session: String) {
        Task { [backend] in
            do {
                try await backend.api.machines.endSession(session: session)
            } catch {
                // The session ends by itself after 30 minutes; the password goes with it then.
                ClientLog.shared.warning("machines: the setup session could not be ended now: "
                    + error.localizedDescription)
            }
        }
    }

    func rename(machineId: String, name: String) async -> String? {
        do {
            _ = try await backend.api.machines.rename(machineId: machineId, name: name)
            return nil
        } catch let error as BackendError where error.code == .invalidArgument {
            return texts.machineNameInvalid
        } catch {
            ClientLog.shared.error("machines: could not rename \(machineId): \(error.localizedDescription)")
            return "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    func remove(_ machine: Machine) async {
        let texts = texts
        guard await Dialogs.shared.confirm(Texts.format(texts.removeMachineTitle, machine.name), texts.removeMachineText,
                                           accept: texts.removeMachineConfirm, cancel: texts.cancel, destructive: true)
        else { return }
        do {
            try await backend.api.machines.remove(machineId: machine.id)
        } catch {
            ClientLog.shared.error("machines: could not remove \(machine.id): \(error.localizedDescription)")
            await Dialogs.shared.alert(texts.actionError, error.localizedDescription)
        }
    }

    func pickKeyFile() async -> String? {
        await Dialogs.shared.pickFile(title: texts.keyFileField,
                                      startIn: FileManager.default.homeDirectoryForCurrentUser
                                          .appendingPathComponent(".ssh"))
    }

    func openAddMachine() {
        openAddMachineWindow?()
    }

    func openClean(_ machine: Machine) {
        openCleanWindow?(machine)
    }
}
