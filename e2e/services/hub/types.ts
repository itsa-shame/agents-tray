/** Something a program in the sandbox sent outward, as the hub received it. */
export interface SinkRecord {
  readonly seq: number;
  readonly time: string;
  readonly method: string;
  readonly path: string;
  readonly kind: string;
  /** For `/net` records: the host the program meant to reach, and the query it sent. */
  readonly host?: string;
  readonly query?: string;
  /** The request's headers, secrets (authorization, keys, cookies) left out. */
  readonly headers: Readonly<Record<string, string>>;
  readonly body: unknown;
}

/** A command line the app gave the terminal (the terminal stand-in's `/sink/terminal` record). */
export interface TerminalRequest {
  readonly terminal?: string;
  readonly folder: string;
  readonly program: string;
  readonly arguments: readonly string[];
}

/** What was typed into an agent's session (AgentInput's `/sink/input` record): a paste's text, or an Enter. */
export interface TypedInput {
  readonly pid: number;
  readonly text?: string;
  readonly enter?: boolean;
}

/** The agents the stand-ins play, as they register (`agy` for the Antigravity CLI). */
export type AgentKind = 'claude' | 'codex' | 'agy';

/** What an emulator tells the hub when it starts (ClaudeEmulator.Describe). */
export interface AgentInfo {
  readonly kind: string;
  readonly pid: number;
  readonly sessionId?: string;
  readonly cwd?: string;
  readonly version?: string;
  readonly args?: readonly string[];
  readonly account?: string | null;
  readonly hasToken?: boolean;
  readonly executable?: string;
  /** Claude: the version its background updater installed as the session started; null when there was none. */
  readonly updatedTo?: string | null;
  /** Codex: the folder it runs on (CODEX_HOME, else ~/.codex); agy: its --gemini_dir folder. */
  readonly codexHome?: string;
  readonly geminiDir?: string;
  /** agy: whether its folder held a login once it started (it signs in first when not). */
  readonly signedIn?: boolean;
  /** Claude: the prompt of a run without a terminal (`--print`). */
  readonly headless?: string;
  /** The agent's environment as the app gave it; a variable named like a secret reads `<set>` (EnvironmentReport). */
  readonly env?: Readonly<Record<string, string>>;
}

/** A step of an emulator's script; `type` picks it (prompt, status, statusline, rename, shell, exit). */
export interface AgentCommand {
  readonly type: string;
  readonly [field: string]: unknown;
}

export interface AgentEvent {
  readonly type: string;
  readonly command?: string;
  readonly ok?: boolean;
  readonly error?: string;
  readonly [field: string]: unknown;
}
