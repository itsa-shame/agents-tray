import AgentsToolkitPresentation
import AgentsToolkitProtocol
import Foundation

/// Made-up servers for `--screenshots` (docs/remote-agents/ui.md; the Windows client's DemoMachines): the demo backend
/// sets no server up, so the run lays these over its answers — a connected "build box" at 203.0.113.10 with two
/// subscriptions, a session in a terminal and a detached one, three folders (conflicts and a diverged branch, a first
/// copy, in step), and an unreachable "lab". Neutral, documentation-only addresses and paths.
@MainActor
enum DemoMachines {
    static let buildId = "build-box"
    static let labId = "lab"
    static let site = "/Users/user/Projects/site"
    static let api = "/Users/user/Projects/api"
    static let docs = "/Users/user/Projects/docs"
    private static let projects = "/home/agents-toolkit/projects/"

    static func machines(_ local: Machine, build: String, now: Date) -> [Machine] {
        [
            local,
            Machine(id: buildId, name: "build box",
                    endpoint: SshEndpoint(address: "203.0.113.10", user: "agents-toolkit",
                                          identityFile: "/Users/user/.ssh/id_ed25519"),
                    knownBuild: build, connection: MachineConnection(state: .connected, since: now.addingTimeInterval(-2520))),
            Machine(id: labId, name: "lab", endpoint: SshEndpoint(address: "198.51.100.7", port: 2222, user: "agents-toolkit"),
                    knownBuild: build,
                    connection: MachineConnection(state: .unreachable, since: now.addingTimeInterval(-180),
                                                  problem: .unreachable,
                                                  detail: "ssh: connect to host 198.51.100.7 port 2222: Operation timed out",
                                                  retryAt: now.addingTimeInterval(50)))
        ]
    }

    /// This computer's subscriptions with the servers' after them.
    static func state(_ local: PublishedState, now: Date) -> PublishedState {
        let accounts = local.accounts
        let servers = [
            Account(id: "main", name: Account.defaultMainName, isMain: true, createdAt: now, agent: .claude, machineId: buildId),
            Account(id: "codex", name: Account.defaultMainName, isMain: true, createdAt: now, agent: .codex, machineId: buildId),
            Account(id: "main", name: Account.defaultMainName, isMain: true, createdAt: now, agent: .claude, machineId: labId)
        ]
        return PublishedState(
            config: local.config,
            accounts: AccountsState(accounts: accounts.accounts + servers, defaultAccountId: accounts.defaultAccountId,
                                    defaultCodexAccountId: accounts.defaultCodexAccountId,
                                    defaultAntigravityAccountId: accounts.defaultAntigravityAccountId),
            servers: [ServerSettings(machineId: buildId), ServerSettings(machineId: labId)])
    }

    /// The demo's scan with the servers' parts, usage and sessions laid over it.
    static func scan(_ local: SessionsSnapshot, now: Date) -> SessionsSnapshot {
        var usage = local.usage
        usage[SubscriptionKeys.of(buildId, "main")] = limits(37, 18, machineId: buildId, now: now, age: 60)
        usage[SubscriptionKeys.of(labId, "main")] = limits(64, 51, machineId: labId, now: now, age: 3600)
        let recent = RecentSession(sessionId: "22222222-3333-4444-8555-666666666666", title: "Tidy the API's errors",
                                   cwd: projects + "api-5e6f7a8b", lastActivity: now.addingTimeInterval(-7200),
                                   agent: .claude, accountId: "main", promptText: "", machineId: buildId)
        return SessionsSnapshot(
            sessions: serverSessions(now) + local.sessions, error: local.error, usage: usage, mainPlan: local.mainPlan,
            recent: [recent] + local.recent, recentFolders: local.recentFolders, detailed: true, now: now,
            installed: local.installed, signedIn: local.signedIn,
            servers: [
                ServerScan(machineId: buildId, readAt: now, installed: [.claude, .codex], signedIn: [.claude, .codex],
                           mainPlan: "Max 5x"),
                ServerScan(machineId: labId, readAt: now.addingTimeInterval(-3600), installed: [.claude], stale: true)
            ])
    }

    static func folders(now: Date) -> [FolderState] {
        let file = FolderSide(kind: .file, digest: "5d41402abc4b2a76b9719d911017c592")
        return [
            FolderState(machineId: buildId, localFolder: api, serverFolder: projects + "api-5e6f7a8b", activity: .inStep,
                        conflicts: [FolderConflict(path: "README.md", kind: .bothChanged, local: file, server: file)],
                        problems: [FolderProblem(kind: .diverged, detail: "", ref: "refs/heads/main", local: "4b825dc6",
                                                 server: "9a2f61e0")],
                        gitIgnores: ["/node_modules/", "/dist/", "*.log", "!/dist/keep.txt"], ignores: [".env.local"],
                        lineEndings: .lf, repository: true, exchangedAt: now.addingTimeInterval(-120),
                        syncedAt: now.addingTimeInterval(-240), syncedFrom: .server,
                        historyMovedAt: now.addingTimeInterval(-2220), historyMovedFrom: .local),
            FolderState(machineId: buildId, localFolder: docs, serverFolder: projects + "docs-0c1d2e3f",
                        activity: .firstPass,
                        progress: FolderProgress(files: 120, bytes: 3_400_000, totalFiles: 300, totalBytes: 12_000_000)),
            FolderState(machineId: buildId, localFolder: site, serverFolder: projects + "site-1a2b3c4d", activity: .inStep,
                        gitIgnores: ["/node_modules/", "/.next/", "*.log"], repository: true,
                        exchangedAt: now.addingTimeInterval(-60), syncedAt: now.addingTimeInterval(-93_600),
                        syncedFrom: .local)
        ]
    }

    /// Mutagen with the demo folders' sessions and one no mapping owns.
    static func mutagen() -> MutagenInfo {
        let home = "/Users/user/Library/Application Support/AgentsToolkit/mutagen"
        return MutagenInfo(version: "0.18.1", installed: true, executable: home + "/0.18.1/mutagen",
                           dataFolder: home + "/data", daemonRunning: true, sessions: [
            MutagenSessionInfo(name: "at-5e6f7a8b0c1d2e3f", identifier: "sync_8Kq2mVd1Zx7Lr4Tn9Yb3Hc6Wf0Ps5Ug1Ej",
                               status: "watching", machineId: buildId, localFolder: api, serverConnected: true,
                               successfulCycles: 128, conflicts: 1, localFiles: 1204, localBytes: 18_402_117,
                               serverFiles: 1204, serverBytes: 18_402_117),
            MutagenSessionInfo(name: "at-0c1d2e3f4a5b6c7d", identifier: "sync_Tz4Wn8Rb2Ky6Vd0Jm3Qx7Lc1Hs5Pf9Ug2Ea",
                               status: "staging-beta", machineId: buildId, localFolder: docs, serverConnected: true,
                               localFiles: 300, localBytes: 12_000_000, serverFiles: 120, serverBytes: 3_400_000),
            MutagenSessionInfo(name: "at-1a2b3c4d5e6f7a8b", identifier: "sync_Lc5Hs9Pf3Ug7Ea1Tz4Wn8Rb2Ky6Vd0Jm3Qx",
                               status: "watching", machineId: buildId, localFolder: site, serverConnected: true,
                               successfulCycles: 46, localFiles: 2310, localBytes: 64_800_000, serverFiles: 2310,
                               serverBytes: 64_800_000),
            MutagenSessionInfo(name: "at-9e8d7c6b5a4f3e2d", identifier: "sync_Vd0Jm3Qx7Lc1Hs5Pf9Ug2EaTz4Wn8Rb2Ky6",
                               status: "connecting-beta", paused: true, successfulCycles: 7, localFiles: 52,
                               localBytes: 410_000)
        ])
    }

    /// What the review asks before the first copy of a repository with a CRLF tree.
    /// What a server could have: two MCP servers with a key among three, and everything else this computer has on.
    static let access = ServerAccessOffer(
        machineId: buildId,
        servers: [OfferedServer(name: "docs", hasSecrets: false), OfferedServer(name: "issue-tracker", hasSecrets: true),
                  OfferedServer(name: "search", hasSecrets: true)],
        guides: 7, memory: true, agentSessions: true, last: ServerAccessAnswer(servers: ["docs"], guides: true))

    static func review() -> FolderReview {
        FolderReview(machineId: buildId, localFolder: site, repository: true,
                     gitIgnores: ["/node_modules/", "/.next/", "*.log", "/coverage/", "!/coverage/.keep"],
                     ignoredNow: ["node_modules/", ".next/", "coverage/", "debug.log"],
                     crlf: CrlfFacts(files: 412, uncommitted: false))
    }

    private static func serverSessions(_ now: Date) -> [ActiveSession] {
        [
            ActiveSession(pid: 4242, sessionId: "11111111-2222-4333-8444-555555555555", title: "Add the release checklist",
                          status: .busy, cwd: projects + "site-1a2b3c4d", accountId: "main", contextPercent: 34,
                          usedTokens: 68_000, windowTokens: 200_000, model: "claude-opus",
                          startedAt: now.addingTimeInterval(-1500), procStart: 1, agent: .claude, machineId: buildId,
                          launch: "0123456789abcdef0123456789abcdef"),
            ActiveSession(pid: 4317, sessionId: "66666666-7777-4888-9999-000000000000", title: "Fix the flaky upload test",
                          status: .idle, cwd: projects + "api-5e6f7a8b", accountId: "codex", contextPercent: 12,
                          model: "gpt-5", startedAt: now.addingTimeInterval(-7200), procStart: 2, agent: .codex,
                          machineId: buildId, launch: "fedcba9876543210fedcba9876543210", detached: true)
        ]
    }

    private static func limits(_ fiveHour: Double, _ weekly: Double, machineId: String, now: Date, age: TimeInterval)
        -> AccountUsage
    {
        AccountUsage(accountId: "main", windows: [
            UsageWindow(window: .fiveHour, state: WindowState(percent: fiveHour, resetsAt: now.addingTimeInterval(9000),
                                                              isReset: false)),
            UsageWindow(window: .weekly, state: WindowState(percent: weekly, resetsAt: now.addingTimeInterval(345_600),
                                                            isReset: false))
        ], observedAt: now.addingTimeInterval(-age), machineId: machineId)
    }
}

/// The machines' calls answered with made-up values for `--screenshots`: a host key, two public keys, a probe of an
/// Ubuntu server (or one with an older server part there), and a setup that reports its first steps and then waits (or
/// fails at the packages), so each step of the Add machine window can be drawn. Nothing reaches a backend.
@MainActor
final class DemoMachineActions: MachinesActions {
    private static let aptLines = [
        "Reading package lists...", "Building dependency tree...", "The following NEW packages will be installed:",
        "  bubblewrap libevent-core-2.1-7t64 tmux", "Get:1 http://archive.ubuntu.com/ubuntu resolute/main amd64 tmux",
        "Unpacking tmux (3.5a-3) ...", "Setting up tmux (3.5a-3) ..."
    ]

    let progress = RunProgressFeed()
    let thisBuild: String
    /// The probe finds this tray's server part of an older build (decision 20's choice).
    var olderThere = false
    /// The setup fails at the packages step instead of waiting.
    var failSetUp = false

    init(build: String) {
        thisBuild = build
    }

    func hostKey(address: String, port: Int) async throws -> HostKeyOffer {
        HostKeyOffer(address: address, port: port, trusted: false, keyType: "ssh-ed25519",
                     fingerprint: "SHA256:9Q3cT1ZgZbqSyqUGTxQjVHq3XU0aQ7ZlZ0q5cGvYd4E")
    }

    func trustHostKey(address: String, port: Int, fingerprint: String) async throws -> HostKeyOffer {
        HostKeyOffer(address: address, port: port, trusted: true, keyType: "ssh-ed25519", fingerprint: fingerprint)
    }

    func publicKeys() async throws -> [PublicKeyFile] {
        [
            PublicKeyFile(path: "/Users/user/.ssh/id_ed25519.pub", type: "ssh-ed25519",
                          fingerprint: "SHA256:Qb2xk1yO3nH0b3uY7k1uWq8fJ0xQm2p4rT6vS8wX9yA",
                          identityFile: "/Users/user/.ssh/id_ed25519"),
            PublicKeyFile(path: "/Users/user/.ssh/id_rsa.pub", type: "ssh-rsa",
                          fingerprint: "SHA256:3mF8pZ1cV7bN5kL0qW2eR4tY6uI8oP9aS1dF3gH5jK7",
                          identityFile: "/Users/user/.ssh/id_rsa")
        ]
    }

    func createKey() async throws -> PublicKeyFile {
        PublicKeyFile(path: "/Users/user/.ssh/id_ed25519_agents_toolkit.pub", type: "ssh-ed25519",
                      fingerprint: "SHA256:Lk2Jh4Gf6Ds8Aq0Wz1Xc3Vb5Nm7Mq9Rt2Ey4Ui6Op8",
                      identityFile: "/Users/user/.ssh/id_ed25519_agents_toolkit")
    }

    func probe(_ login: SetupLogin) async throws -> MachineProbe {
        MachineProbe(session: "0123456789abcdef0123456789abcdef", osId: "ubuntu", osVersion: "26.04",
                     osName: "Ubuntu 26.04 LTS", cpu: "x86_64", architecture: .x64, rootAccess: .sudoPassword,
                     freeMegabytes: 48_000, glibc: "2.43", systemd: true,
                     missingPackages: olderThere ? [] : ["tmux", "bubblewrap"],
                     existing: olderThere ? ExistingInstall(kind: .older, build: "0.9.0+0123456", userCreated: true) : nil)
    }

    func setUp(run: String, session: String, request: SetupRequest) async throws -> MachineRunOutcome {
        progress.report(MachineProgress(run: run, step: .prepare, state: .running))
        progress.report(MachineProgress(run: run, step: .prepare, state: .done))
        progress.report(MachineProgress(run: run, step: .packages, state: .running))
        for line in Self.aptLines { progress.report(MachineProgress(run: run, step: .packages, state: .running, output: line)) }
        if failSetUp {
            let failure = SetupFailure(reason: .stepFailed, detail: "E: Failed to fetch http://archive.ubuntu.com/ubuntu/"
                + "pool/main/t/tmux/tmux_3.5a-3_amd64.deb  Hash Sum mismatch", step: .packages)
            progress.report(MachineProgress(run: run, step: .packages, state: .failed, failure: failure))
            return MachineRunOutcome(failure: failure)
        }
        // The screenshot shows the run under way: the call answers only when the run ends.
        try await Task.sleep(for: .seconds(3600))
        return MachineRunOutcome()
    }

    func update(run: String, machineId: String) async throws -> MachineRunOutcome { MachineRunOutcome() }

    func clean(run: String, machineId: String?, session: String?, data: CleanData) async throws -> MachineRunOutcome {
        progress.report(MachineProgress(run: run, step: .clean, state: .done))
        progress.report(MachineProgress(run: run, step: .confirm, state: .done))
        return MachineRunOutcome(keptPackages: ["git"])
    }

    func cancel(run: String) async -> Bool { false }
    func endSession(_ session: String) {}
    func rename(machineId: String, name: String) async -> String? { nil }
    func remove(_ machine: Machine) async {}
    func pickKeyFile() async -> String? { nil }
    func openAddMachine() {}
    func openClean(_ machine: Machine) {}
}
