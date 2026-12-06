import type { AgentName } from '../agents/agent-spec';
import type { Sandbox } from '../sandbox/sandbox';
import type { TrayClient } from './tray-client';

/** The three clients, one per OS (the manual plans' folders: docs/testing/<os>/). */
export type ClientOs = 'windows' | 'macos' | 'linux';

/** Where the client's tray icon lives: Windows' notification area, the macOS menu bar, a StatusNotifierItem host. */
export type TrayKind = 'notification-area' | 'menu-bar' | 'status-notifier';

/** How the client keeps a subscription's token in its database: DPAPI, or AES-GCM under a key in the OS key ring. */
export type TokenProtection = 'dpapi' | 'aes-gcm-keyring';

/** An option of the Installations page's "Install with" select. */
export interface InstallMethodOption {
  readonly value: string;
  readonly text: string;
}

/** The OS's package manager the client offers after npm (InstallPlans.Methods), and the tool it runs. */
export interface OsInstallMethod extends InstallMethodOption {
  readonly tool: string;
}

export interface LaunchOptions {
  /** Where the journal, screenshots and the app's output go. */
  readonly artifactsDir: string;
  readonly extraArgs?: readonly string[];
  readonly startTimeoutMs?: number;
}

/** The sandbox's folders a client's data folder is found from (AppPaths). */
export interface DataFolders {
  readonly home: string;
  readonly localAppData: string;
  readonly xdgData: string;
}

/**
 * The OS programs the client drives (its terminal, its key store), played by the sandbox emulator: copied into the
 * sandbox's `bin` under `names`; `absolute` maps the paths the client starts them by to those names (sandbox.json).
 */
export interface ShellTools {
  readonly names: readonly string[];
  readonly absolute: Readonly<Record<string, string>>;
}

/**
 * One OS's client of Agents Tray as the tests see it: how its test build is found, started and stopped, where it keeps
 * its data and CLI, which OS programs it drives, and what it offers that the specs check differently per OS. Specs ask
 * the current client (`CLIENT`, services/clients/index.ts) instead of testing the OS when the difference is the client's.
 */
export interface ClientTarget {
  readonly os: ClientOs;
  /** The head under test, for messages and the report. */
  readonly head: string;
  readonly tray: TrayKind;
  /** Global keyboard shortcuts (Settings › Keyboard shortcuts) exist. */
  readonly globalHotkeys: boolean;
  /** The settings tree's pages, in order (SettingsPageId). */
  readonly settingsPages: readonly string[];
  readonly tokenProtection: TokenProtection;
  readonly osInstallMethod: OsInstallMethod | null;
  /** The client's open issues (docs/testing/KNOWN-ISSUES.md) by id, with what each breaks. */
  readonly knownIssues: Readonly<Record<string, string>>;
  readonly shellTools: ShellTools;

  /** The test build's executable (AGENTS_TRAY_E2E_APP when set). */
  executable(): string;
  /** The agents-tray-cli the client in a sandbox runs (its status line, terminals). */
  cli(dataDir: string): string;
  dataFolder(folders: DataFolders): string;
  /** Puts in place what the client's own setup would before its first start (macOS: the CLI helper). */
  prepare(sandbox: Sandbox): void;
  /** Starts the test build in the sandbox and connects to its engine. */
  launch(sandbox: Sandbox, options: LaunchOptions): Promise<TrayClient>;
  /** The CLI's `run` arguments the client gives a terminal for a new agent in `folder`. */
  runArguments(folder: string, ...rest: string[]): string[];
  /** An agent's own install script's command line as the client shows it and the CLI logs it. */
  installScriptCommand(hubUrl: string, agent: AgentName): string;
}
