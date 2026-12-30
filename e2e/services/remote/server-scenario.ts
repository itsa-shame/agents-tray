/**
 * A fake server's scenario (`<sandbox>/s/<n>/server.json`), as the sandbox's stand-ins read it on every call
 * (e2e/sandbox/AgentsToolkit.Sandbox/Storage/Servers/ServerScenario.cs): change it while the app runs and the next ssh, relay
 * or Mutagen cycle follows. docs/testing/harness/remote.md describes each key.
 */
export interface ServerScenario {
  readonly id?: string;
  /** Where ssh reaches it (made-up: 203.0.113.x). */
  readonly address?: string;
  readonly port?: number;
  /** Its host key: an SSH public key's type and base64 blob (a made-up ed25519 key by default). */
  readonly hostKey?: { readonly type: string; readonly base64: string };
  /** `up`; `unreachable` (connections time out), `refused`, or `cut` (running connections end, new ones time out). */
  readonly connection?: 'up' | 'unreachable' | 'refused' | 'cut';
  readonly logins?: readonly ScenarioLogin[];
  readonly os?: ScenarioOs;
  /** What the probe names missing; setup's packages step adds them. */
  readonly missingPackages?: readonly string[];
  /**
   * An install record found on the server before setup; `owner: 'self'` is this tray install's, another install's is
   * its id (32 hex digits); an owner that is neither makes a record that does not read (broken).
   */
  readonly existing?: ScenarioRecord | null;
  /** An account named like the service user that no record names. */
  readonly serviceUserTaken?: boolean;
  /** Per step (probe, rootCheck, prepare, packages, serviceUser, linger, helper, upload, agent, record, clean). */
  readonly steps?: Readonly<Record<string, ScenarioStep>>;
  /** The build its backend says hello with; unset: the build setup uploaded. */
  readonly build?: string | null;
  /** `auto`: the real server-mode backend on macOS and Linux, played answers on Windows. */
  readonly backend?: 'auto' | 'real' | 'played';
  /** The folder holding this build's CLI and backend (the real backend runs them). */
  readonly serverPart?: string;
  /** The git the server runs. */
  readonly git?: string;
  /** Mutagen's sessions to this server do no cycle while set: both sides can be edited into a conflict. */
  readonly holdSync?: boolean;
  /** Mutagen fails to end a session of this server. */
  readonly keepSessions?: boolean;
  /** The agents' versions setup installs, by command name (`claude`, `codex`, `agy`). */
  readonly agents?: Readonly<Record<string, string>>;
  /** A played backend's usage by subscription id: `{ main: { fiveHour: 42, weekly: 17, plan: 'max' } }`. */
  readonly usage?: Readonly<Record<string, { readonly fiveHour?: number; readonly weekly?: number; readonly plan?: string }>>;
  /**
   * A played backend's finished sessions (`sessions.history`), as the protocol's RecentSession: the session's id, title,
   * folder (the copy's server path), last activity (ISO time) and agent. A real backend reads its agents' files instead.
   */
  readonly history?: readonly ScenarioRecent[];
}

/** A finished session a played backend lists (RecentSession on the wire). */
export interface ScenarioRecent {
  readonly sessionId: string;
  readonly title: string;
  readonly cwd: string;
  readonly lastActivity: string;
  readonly agent?: 'claude' | 'codex' | 'antigravity';
}

export interface ScenarioLogin {
  readonly user: string;
  readonly password?: string;
  readonly access?: 'sudoPassword' | 'sudoNoPassword' | 'root' | 'noSudo' | 'notAllowed';
  readonly sudoRs?: boolean;
  readonly passwordExpired?: boolean;
  /** Public key lines the login accepts. */
  readonly keys?: readonly string[];
}

export interface ScenarioOs {
  readonly id?: string;
  readonly version?: string;
  readonly name?: string;
  readonly machine?: string;
  readonly glibc?: string;
  readonly freeKb?: number;
  readonly systemd?: boolean;
}

export interface ScenarioRecord {
  readonly owner?: string;
  readonly build?: string;
  readonly state?: 'installing' | 'installed' | 'cleaned';
  readonly packagesAdded?: readonly string[];
  readonly userCreated?: boolean;
  readonly lingerSet?: boolean;
}

export interface ScenarioStep {
  readonly failExit?: number;
  readonly failRefused?: string;
  readonly failError?: string;
  /** Sessions of this step cut before it reports (the same job then finishes on the retry). */
  readonly cutTimes?: number;
  readonly delayMs?: number;
}

/** What the stand-ins changed on the server (`state.json`). */
export interface ServerState {
  readonly record?: { readonly owner: string; readonly build: string; readonly state: string; readonly packagesAdded: string[];
    readonly userCreated: boolean; readonly lingerSet: boolean } | null;
  readonly serviceUser?: boolean;
  readonly linger?: boolean;
  readonly helper?: boolean;
  readonly packages?: string[];
  readonly build?: string | null;
  readonly agents?: Record<string, string>;
}

/** One call a stand-in played for the server (`calls.jsonl`): who, what, how it ended. */
export interface ServerCall {
  readonly time: string;
  /** `ssh`, `tmux`, `mutagen`, `backend` (a played backend's method). */
  readonly program: string;
  /** ssh: `step`, `upload`, `helper`, `relay`, `attach`, `terminal`, `git`, `denied`, `hostKey`, `unreachable`… */
  readonly kind: string;
  readonly user?: string;
  readonly auth?: string;
  readonly step?: string;
  readonly [key: string]: unknown;
}
