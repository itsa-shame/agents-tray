import AgentsToolkitProtocol
import Foundation

/// The address, port and login as the server step checked them.
struct CheckedServer: Sendable {
    let address: String
    let port: Int
    let user: String
}

/// The first two steps: the server (address, port, login, how it signs in, a key file or "as in my SSH configuration",
/// the password field's label) checked as ssh would read it, then its host key read and shown, and trusted once the
/// user confirms it (a key that changed meanwhile is shown again, untrusted).
extension AddMachineModel {
    public var isPasswordAuth: Bool { auth == .password }
    public var isKeyFileAuth: Bool { auth == .keyFile }
    public var isSshConfigAuth: Bool { auth == .sshConfig }

    /// The login's password, or a key login's sudo password (optional).
    public var passwordLabel: String { isPasswordAuth ? texts.passwordField : texts.sudoPasswordField }

    /// The host key step's button: "Trust and continue", or "Next" for a key trusted already.
    public var trustText: String { hostKeyTrusted ? texts.next : texts.trustHostKey }

    public func chooseAuth(_ choice: SetupAuth) {
        auth = choice
    }

    public func browseKey() async {
        if let file = await actions.pickKeyFile() { keyFile = file }
    }

    /// Next on the server step: the values checked, then the host key as the server presents it now.
    public func next() async {
        guard !isBusy, let server = checkedServer() else { return }
        // Another server, or another login: the session of an earlier probe is of no use any more.
        endSession()
        busy(texts.readingHostKey)
        defer { isBusy = false }
        do {
            show(try await actions.hostKey(address: server.address, port: server.port))
        } catch {
            showError(error)
        }
    }

    /// "Trust and continue": trusted while the server still presents that key; else the new one is shown.
    public func trust() async {
        guard !isBusy, let server = checkedServer() else { return }
        if hostKeyTrusted { return await enterAccess() }

        busy(texts.readingHostKey)
        let offer: HostKeyOffer
        do {
            offer = try await actions.trustHostKey(address: server.address, port: server.port, fingerprint: fingerprint)
        } catch {
            isBusy = false
            return showError(error)
        }
        isBusy = false
        if let failure = offer.failure {
            showFailure(failure)
        } else if offer.trusted {
            // Back from Access shows it as trusted ("This key is trusted already.", Next), not to be trusted again.
            hostKeyTrusted = true
            hostKeyMoved = false
            await enterAccess()
        } else {
            hostKeyType = offer.keyType ?? ""
            fingerprint = offer.fingerprint ?? ""
            hostKeyMoved = true
        }
    }

    /// The address, port and login as checked; nil (and the error shown) when one does not read.
    func checkedServer() -> CheckedServer? {
        let host = address.trimmingCharacters(in: .whitespacesAndNewlines)
        guard SshEndpoint.isAddress(host) else {
            error = texts.addressInvalid
            return nil
        }
        let portString = portText.trimmingCharacters(in: .whitespacesAndNewlines)
        // Digits only, as .NET's NumberStyles.None reads them: no sign, no spaces inside.
        guard portString.allSatisfy({ ("0"..."9").contains($0) }), let port = Int(portString), SshEndpoint.isPort(port)
        else {
            error = texts.portInvalid
            return nil
        }
        let user = login.trimmingCharacters(in: .whitespacesAndNewlines)
        guard SshEndpoint.isUser(user) else {
            error = texts.loginInvalid
            return nil
        }
        if isKeyFileAuth && keyFile.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            error = texts.keyFileMissing
            return nil
        }
        return CheckedServer(address: host, port: port, user: user)
    }

    private func show(_ offer: HostKeyOffer) {
        if let failure = offer.failure { return showFailure(failure) }
        hostKeyType = offer.keyType ?? ""
        fingerprint = offer.fingerprint ?? ""
        hostKeyTrusted = offer.trusted
        hostKeyMoved = false
        step = .hostKey
    }
}
