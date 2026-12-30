// The types of a server's setup before its run (docs/protocol/types.md), kept in step with C#'s AgentsToolkit.Domain.Machines
// by hand: the host key, the user's public keys, the setup login, the probe, the setup request; the comment over each
// names its C# type. The runs' types are in MachineRuns.swift.

import Foundation

/// AgentsToolkit.Domain.Machines.ExistingInstall
public struct ExistingInstall: WireModel {
    public let kind: ExistingInstallKind
    /// The build it records (`<Version>+<commit>`); nil when none is recorded or it does not read.
    public let build: String?
    /// Whether its setup created the service user (a full clean removes it then).
    public let userCreated: Bool
    /// The packages its setup added, dependencies included (a clean removes them).
    public let packagesAdded: [String]

    public init(kind: ExistingInstallKind, build: String? = nil, userCreated: Bool = false, packagesAdded: [String] = []) {
        self.kind = kind
        self.build = build
        self.userCreated = userCreated
        self.packagesAdded = packagesAdded
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case build
        case userCreated
        case packagesAdded
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ExistingInstallKind.self, forKey: .kind)
        build = try container.decodeIfPresent(String.self, forKey: .build)
        userCreated = try container.decodeIfPresent(Bool.self, forKey: .userCreated) ?? false
        packagesAdded = try container.decodeIfPresent([String].self, forKey: .packagesAdded) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encodeIfPresent(build, forKey: .build)
        try container.encode(userCreated, forKey: .userCreated)
        try container.encode(packagesAdded, forKey: .packagesAdded)
    }
}

/// AgentsToolkit.Domain.Machines.ExistingInstallKind
public enum ExistingInstallKind: String, WireEnum {
    case current
    case older
    case newer
    case incomplete
    case foreign
    case broken
}

/// AgentsToolkit.Domain.Machines.HostKeyOffer: a server's host key as it presents it now, for the user to confirm.
public struct HostKeyOffer: WireModel {
    public let address: String
    public let port: Int
    /// Whether the tray's or the user's known hosts already trust this key for this address and port.
    public let trusted: Bool
    /// `ssh-ed25519`, `ecdsa-sha2-nistp256`…; nil when no key came.
    public let keyType: String?
    /// As ssh shows it (`SHA256:` and the blob's SHA-256 in base64 without padding); nil when no key came.
    public let fingerprint: String?
    /// Why no key came (no ssh, unreachable); nil when one came.
    public let failure: SetupFailure?

    public init(address: String, port: Int, trusted: Bool, keyType: String? = nil, fingerprint: String? = nil,
                failure: SetupFailure? = nil) {
        self.address = address
        self.port = port
        self.trusted = trusted
        self.keyType = keyType
        self.fingerprint = fingerprint
        self.failure = failure
    }

    private enum CodingKeys: String, CodingKey {
        case address
        case port
        case trusted
        case keyType
        case fingerprint
        case failure
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        address = try container.decode(String.self, forKey: .address)
        port = try container.decode(Int.self, forKey: .port)
        trusted = try container.decode(Bool.self, forKey: .trusted)
        keyType = try container.decodeIfPresent(String.self, forKey: .keyType)
        fingerprint = try container.decodeIfPresent(String.self, forKey: .fingerprint)
        failure = try container.decodeIfPresent(SetupFailure.self, forKey: .failure)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(address, forKey: .address)
        try container.encode(port, forKey: .port)
        try container.encode(trusted, forKey: .trusted)
        try container.encodeIfPresent(keyType, forKey: .keyType)
        try container.encodeIfPresent(fingerprint, forKey: .fingerprint)
        try container.encodeIfPresent(failure, forKey: .failure)
    }
}

/// AgentsToolkit.Domain.Machines.MachineProbe: what the setup login found on a server, and the setup session it opened
/// (`machines.setUp` and `machines.clean` name the session, so the password is sent once).
public struct MachineProbe: WireModel {
    /// The setup session (random, 30 minutes at most); nil when the login or root access failed.
    public let session: String?
    /// Why the server cannot be set up as it is; nil when it can.
    public let failure: SetupFailure?
    /// `ID` of /etc/os-release: `debian`, `ubuntu`.
    public let osId: String?
    /// `VERSION_ID` of /etc/os-release: `12`, `24.04`.
    public let osVersion: String?
    /// `PRETTY_NAME` of /etc/os-release.
    public let osName: String?
    /// The processor as `uname -m` names it: `x86_64`, `aarch64`.
    public let cpu: String?
    /// The server part's build for it; nil for an architecture it is not built for.
    public let architecture: ServerArchitecture?
    /// How the login reaches root; nil when it does not.
    public let rootAccess: RootAccess?
    /// Free space under /home, in MiB.
    public let freeMegabytes: Int
    /// The C library's version: `2.36`.
    public let glibc: String?
    /// Whether systemd runs (linger is possible).
    public let systemd: Bool
    /// The packages setup would add (sudo among them when it is missing).
    public let missingPackages: [String]
    /// A server part already there, by its install record; nil when there is none.
    public let existing: ExistingInstall?

    public init(session: String? = nil, failure: SetupFailure? = nil, osId: String? = nil, osVersion: String? = nil,
                osName: String? = nil, cpu: String? = nil, architecture: ServerArchitecture? = nil,
                rootAccess: RootAccess? = nil, freeMegabytes: Int = 0, glibc: String? = nil, systemd: Bool = false,
                missingPackages: [String] = [], existing: ExistingInstall? = nil) {
        self.session = session
        self.failure = failure
        self.osId = osId
        self.osVersion = osVersion
        self.osName = osName
        self.cpu = cpu
        self.architecture = architecture
        self.rootAccess = rootAccess
        self.freeMegabytes = freeMegabytes
        self.glibc = glibc
        self.systemd = systemd
        self.missingPackages = missingPackages
        self.existing = existing
    }

    private enum CodingKeys: String, CodingKey {
        case session
        case failure
        case osId
        case osVersion
        case osName
        case cpu
        case architecture
        case rootAccess
        case freeMegabytes
        case glibc
        case systemd
        case missingPackages
        case existing
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        session = try container.decodeIfPresent(String.self, forKey: .session)
        failure = try container.decodeIfPresent(SetupFailure.self, forKey: .failure)
        osId = try container.decodeIfPresent(String.self, forKey: .osId)
        osVersion = try container.decodeIfPresent(String.self, forKey: .osVersion)
        osName = try container.decodeIfPresent(String.self, forKey: .osName)
        cpu = try container.decodeIfPresent(String.self, forKey: .cpu)
        architecture = try container.decodeIfPresent(ServerArchitecture.self, forKey: .architecture)
        rootAccess = try container.decodeIfPresent(RootAccess.self, forKey: .rootAccess)
        freeMegabytes = try container.decodeIfPresent(Int.self, forKey: .freeMegabytes) ?? 0
        glibc = try container.decodeIfPresent(String.self, forKey: .glibc)
        systemd = try container.decodeIfPresent(Bool.self, forKey: .systemd) ?? false
        missingPackages = try container.decodeIfPresent([String].self, forKey: .missingPackages) ?? []
        existing = try container.decodeIfPresent(ExistingInstall.self, forKey: .existing)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(session, forKey: .session)
        try container.encodeIfPresent(failure, forKey: .failure)
        try container.encodeIfPresent(osId, forKey: .osId)
        try container.encodeIfPresent(osVersion, forKey: .osVersion)
        try container.encodeIfPresent(osName, forKey: .osName)
        try container.encodeIfPresent(cpu, forKey: .cpu)
        try container.encodeIfPresent(architecture, forKey: .architecture)
        try container.encodeIfPresent(rootAccess, forKey: .rootAccess)
        try container.encode(freeMegabytes, forKey: .freeMegabytes)
        try container.encodeIfPresent(glibc, forKey: .glibc)
        try container.encode(systemd, forKey: .systemd)
        try container.encode(missingPackages, forKey: .missingPackages)
        try container.encodeIfPresent(existing, forKey: .existing)
    }
}

/// AgentsToolkit.Domain.Machines.PublicKeyFile: a public key of the user's (one of `~/.ssh/*.pub`), which setup authorizes
/// for the service user.
public struct PublicKeyFile: WireModel {
    /// The `.pub` file's full path.
    public let path: String
    /// `ssh-ed25519`, `ssh-rsa`…
    public let type: String
    /// As ssh shows it.
    public let fingerprint: String
    /// The key line's comment; nil when it has none.
    public let comment: String?
    /// The private key beside it (the path without `.pub`), which the stored machine names; nil when there is none.
    public let identityFile: String?

    public init(path: String, type: String, fingerprint: String, comment: String? = nil, identityFile: String? = nil) {
        self.path = path
        self.type = type
        self.fingerprint = fingerprint
        self.comment = comment
        self.identityFile = identityFile
    }

    private enum CodingKeys: String, CodingKey {
        case path
        case type
        case fingerprint
        case comment
        case identityFile
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        path = try container.decode(String.self, forKey: .path)
        type = try container.decode(String.self, forKey: .type)
        fingerprint = try container.decode(String.self, forKey: .fingerprint)
        comment = try container.decodeIfPresent(String.self, forKey: .comment)
        identityFile = try container.decodeIfPresent(String.self, forKey: .identityFile)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(path, forKey: .path)
        try container.encode(type, forKey: .type)
        try container.encode(fingerprint, forKey: .fingerprint)
        try container.encodeIfPresent(comment, forKey: .comment)
        try container.encodeIfPresent(identityFile, forKey: .identityFile)
    }
}

/// AgentsToolkit.Domain.Machines.RootAccess
public enum RootAccess: String, WireEnum {
    case root
    case sudoNoPassword
    case sudoPassword
}

/// AgentsToolkit.Domain.Machines.ServerArchitecture
public enum ServerArchitecture: String, WireEnum {
    case x64
    case arm64
}

/// AgentsToolkit.Domain.Machines.SetupAuth
public enum SetupAuth: String, WireEnum {
    case password
    case keyFile
    case sshConfig
}

/// AgentsToolkit.Domain.Machines.SetupLogin: the setup login of the Add machine form (root or a sudo user), for one probe;
/// never stored. Its password is never printed: the description, the debug description and the mirror leave it out.
public struct SetupLogin: WireModel {
    /// A host name or an IP address.
    public let address: String
    public let port: Int
    public let user: String
    public let auth: SetupAuth
    /// The private key's full path on this computer, for `keyFile`.
    public let identityFile: String?
    /// The login's password (`password`), or the sudo password of a key login; else nil.
    public let password: String?

    public init(address: String, port: Int, user: String, auth: SetupAuth, identityFile: String? = nil,
                password: String? = nil) {
        self.address = address
        self.port = port
        self.user = user
        self.auth = auth
        self.identityFile = identityFile
        self.password = password
    }

    private enum CodingKeys: String, CodingKey {
        case address
        case port
        case user
        case auth
        case identityFile
        case password
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        address = try container.decode(String.self, forKey: .address)
        port = try container.decode(Int.self, forKey: .port)
        user = try container.decode(String.self, forKey: .user)
        auth = try container.decode(SetupAuth.self, forKey: .auth)
        identityFile = try container.decodeIfPresent(String.self, forKey: .identityFile)
        password = try container.decodeIfPresent(String.self, forKey: .password)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(address, forKey: .address)
        try container.encode(port, forKey: .port)
        try container.encode(user, forKey: .user)
        try container.encode(auth, forKey: .auth)
        try container.encodeIfPresent(identityFile, forKey: .identityFile)
        try container.encodeIfPresent(password, forKey: .password)
    }
}

/// Everything but the password, for logs and test output (C#'s PrintMembers).
extension SetupLogin: CustomStringConvertible, CustomDebugStringConvertible, CustomReflectable {
    public var description: String {
        "SetupLogin(address: \(address), port: \(port), user: \(user), auth: \(auth), "
            + "identityFile: \(identityFile ?? "nil"), password: \(passwordMark))"
    }

    public var debugDescription: String { description }

    public var customMirror: Mirror {
        Mirror(self, children: ["address": address, "port": port, "user": user, "auth": auth,
                                "identityFile": identityFile as Any, "password": passwordMark],
               displayStyle: .struct)
    }

    /// What stands for the password where the login is printed.
    private var passwordMark: String { password == nil ? "none" : "(hidden)" }
}

/// AgentsToolkit.Domain.Machines.SetupRequest: what the Add machine form asks of a setup, beyond the login its session holds.
public struct SetupRequest: WireModel {
    /// The machine's name in the tray.
    public let name: String
    /// The `.pub` file to authorize for the service user (`machines.publicKeys`).
    public let publicKey: String
    /// The agents' CLIs to install, each by its vendor's installer.
    public let agents: [AgentKind]
    /// True: the service user may use sudo without a password (decision 24); nil leaves the rule as it is.
    public let agentsSudo: Bool?

    public init(name: String, publicKey: String, agents: [AgentKind], agentsSudo: Bool? = nil) {
        self.name = name
        self.publicKey = publicKey
        self.agents = agents
        self.agentsSudo = agentsSudo
    }

    private enum CodingKeys: String, CodingKey {
        case name
        case publicKey
        case agents
        case agentsSudo
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        name = try container.decode(String.self, forKey: .name)
        publicKey = try container.decode(String.self, forKey: .publicKey)
        agents = try container.decodeIfPresent([AgentKind].self, forKey: .agents) ?? []
        agentsSudo = try container.decodeIfPresent(Bool.self, forKey: .agentsSudo)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(name, forKey: .name)
        try container.encode(publicKey, forKey: .publicKey)
        try container.encode(agents, forKey: .agents)
        try container.encodeIfPresent(agentsSudo, forKey: .agentsSudo)
    }
}
