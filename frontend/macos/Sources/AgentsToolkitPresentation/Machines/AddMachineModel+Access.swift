import AgentsToolkitProtocol
import Foundation

/// A public key the access step offers: its `.pub` path as the value, "id_ed25519.pub · ssh-ed25519 · SHA256:…" as its
/// text ("(in the SSH agent)" after one without a private key file).
public struct KeyOption: Sendable, Hashable, Identifiable {
    public let path: String
    public let text: String

    public var id: String { path }
}

/// The access step: the server's name in the tray, the public key the agents' account gets (one of the user's
/// `~/.ssh/*.pub`, or a new pair made there), the agents to install, and decision 22's note.
extension AddMachineModel {
    public var keyOptions: [KeyOption] {
        keys.map { KeyOption(path: $0.path, text: keyText($0)) }
    }

    public var hasNoKeys: Bool { keys.isEmpty && keysRead }

    public var canCheck: Bool { !isBusy && selectedKey != nil }

    public var agentChoices: [AgentChoice] {
        AgentKind.ordered.map {
            AgentChoice(agent: $0, isChecked: chosenAgents.contains($0), isLocked: $0 == embedding?.requiredAgent)
        }
    }

    /// Inside another flow: why its agent stays ticked ("Codex is installed for the new subscription"); else empty.
    public var requiredAgentNote: String {
        embedding.map { Texts.format(texts.agentRequiredNote, $0.requiredAgent.displayName) } ?? ""
    }

    /// The agents chosen, in the order the tray lists agents.
    var chosenAgentList: [AgentKind] {
        AgentKind.ordered.filter(chosenAgents.contains)
    }

    public func chooseKey(_ path: String) {
        guard keys.contains(where: { $0.path == path }) else { return }
        selectedKey = path
    }

    public func toggleAgentsSudo() {
        agentsSudo.toggle()
    }

    public func toggleAgent(_ agent: AgentKind) {
        guard agent != embedding?.requiredAgent else { return }
        if chosenAgents.contains(agent) {
            chosenAgents.remove(agent)
        } else {
            chosenAgents.insert(agent)
        }
    }

    /// New key pair: an ed25519 pair made in `~/.ssh`, then chosen.
    public func newKey() async {
        guard !isBusy else { return }
        busy(texts.checking)
        defer { isBusy = false }
        do {
            let created = try await actions.createKey()
            showKeys(keys.filter { $0.path != created.path } + [created], select: created.path)
        } catch {
            showError(error)
        }
    }

    /// The access step opens: the name starts as the address; the keys are read once.
    func enterAccess() async {
        if name.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            name = address.trimmingCharacters(in: .whitespacesAndNewlines)
        }
        step = .access
        guard !keysRead else { return }
        busy(texts.checking)
        defer { isBusy = false }
        do {
            showKeys(try await actions.publicKeys(), select: nil)
        } catch {
            showError(error)
        }
    }

    /// The keys listed; the chosen one kept, else `select`, else an ed25519 one, else the first.
    private func showKeys(_ found: [PublicKeyFile], select: String?) {
        keys = found
        keysRead = true
        if let select {
            selectedKey = select
        } else if !found.contains(where: { $0.path == selectedKey }) {
            selectedKey = found.first { $0.type == "ssh-ed25519" }?.path ?? found.first?.path
        }
    }

    private func keyText(_ key: PublicKeyFile) -> String {
        let text = "\((key.path as NSString).lastPathComponent) · \(key.type) · \(key.fingerprint)"
        return key.identityFile == nil ? Texts.format(texts.keyInAgent, text) : text
    }
}
