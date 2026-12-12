import * as crypto from 'node:crypto';
import * as fs from 'node:fs';
import * as os from 'node:os';
import * as path from 'node:path';
import { isMac } from '../../helpers/paths';
import { CLIENT } from '../clients';
import { remoteEnvironment, machineEnvironment } from './environment';
import { remotePrograms } from '../remote/remote-tools';
import { toolLayout, type ToolName } from './tools';

/**
 * One test's machine: a folder tree that stands in for the user's home, application data, program files and temp,
 * the sandbox file the test build reads (AGENTS_TRAY_SANDBOX, see Machine and SandboxFile in Core), and the
 * environment the app is started with. Nothing of the real user's profile, PATH or agents is visible inside.
 */
export interface Sandbox {
  readonly root: string;
  readonly home: string;
  readonly localAppData: string;
  readonly appData: string;
  readonly programFiles: string;
  readonly temp: string;
  /** Put first on PATH: the harness's stand-ins (terminal, agents) go here. */
  readonly bin: string;
  /** The app's data folder inside the sandbox (AppPaths): the settings database, logs, status records. */
  readonly dataDir: string;
  /** Where the engine listens and announces itself (engine.json). */
  readonly controlDir: string;
  readonly file: string;
  readonly userEnvironmentFile: string;
  /** The package managers the sandbox has (tools.ts puts them in place; their folders are on PATH). */
  readonly tools: readonly ToolName[];
  readonly env: Readonly<Record<string, string>>;
}

export interface SandboxOptions {
  /** The harness hub programs in the sandbox reach (AGENTS_TRAY_HUB). */
  readonly hubUrl?: string;
  /** URL prefixes redirected to local stand-ins; every other URL is blocked. */
  readonly urls?: Readonly<Record<string, string>>;
  /** Absolute program paths started as another program (macOS: /usr/bin/osascript). */
  readonly programs?: Readonly<Record<string, string>>;
  /** Package managers to have (npm, WinGet): their folders join PATH after `bin`. */
  readonly tools?: readonly ToolName[];
  /**
   * Remote agents (docs/testing/harness/remote.md): the system's ssh and ssh-keygen mapped to the stand-ins in `bin`, the
   * server part's archives named for the backend (AGENTS_TRAY_SERVER_PACKAGES), git on PATH on Windows.
   */
  readonly remote?: boolean;
}

/**
 * Where this run's sandboxes go. On macOS the real /tmp (/private/tmp: processes see real paths) rather than the
 * per-user temp folder (/var/folders/…/T), with short names: a Unix socket's path is limited to 104 bytes there, and the
 * app's instance socket lies deep in the sandbox's data folder (…/home/Library/Application Support/AgentsTray/instance).
 */
const runRoot = isMac
  ? path.join(fs.realpathSync('/tmp'), 'at-e2e', `${process.pid.toString(36)}${Date.now().toString(36).slice(-4)}`)
  : path.join(os.tmpdir(), 'at-e2e', `${process.pid}-${Date.now().toString(36)}`);

/**
 * Removes a folder of this run: a test's sandbox once its artifacts are kept, the run's root at exit. Processes that
 * still hold files there (an agent stopping) get a few retries; what stays is reported, not fatal.
 */
export function removeRunFolder(folder: string): void {
  try {
    fs.rmSync(folder, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
  } catch (error) {
    console.warn(`[e2e] could not remove ${folder}: ${(error as Error).message}`);
  }
}

process.on('exit', () => removeRunFolder(runRoot));

/** A folder the sandboxes of this run share (a copy of Node.js for npm), created when first asked for. */
export function runFolder(name: string): string {
  return path.join(runRoot, name);
}

/** A project folder under the sandbox's home (`<home>/work/<name>`), made if missing. */
export function workFolder(sandbox: Sandbox, name: string): string {
  const folder = path.join(sandbox.home, 'work', name);
  fs.mkdirSync(folder, { recursive: true });
  return folder;
}

/** The sandbox's key ring (`keyring.json`): what the security / secret-tool stand-ins keep for the app. */
export function keyRing(sandbox: Sandbox): Record<string, string> {
  return JSON.parse(fs.readFileSync(path.join(sandbox.root, 'keyring.json'), 'utf8')) as Record<string, string>;
}

export function createSandbox(options: SandboxOptions = {}): Sandbox {
  const root = path.join(runRoot, crypto.randomBytes(3).toString('hex'));
  const home = path.join(root, 'home');
  const localAppData = path.join(home, 'AppData', 'Local');
  const appData = path.join(home, 'AppData', 'Roaming');
  const programFiles = path.join(root, 'programs');
  const temp = path.join(root, 'tmp');
  const bin = path.join(root, 'bin');
  const controlDir = path.join(root, 'c');
  // The system-wide folders the app looks into on macOS and Linux (/usr/local/bin, /opt/homebrew…), empty: a real
  // agent or package manager installed there stays out (Machine.SystemRoot).
  const systemRoot = path.join(root, 'system');
  const xdgData = path.join(home, '.local', 'share');
  const dataDir = CLIENT.dataFolder({ home, localAppData, xdgData });
  for (const folder of [home, localAppData, appData, programFiles, temp, bin, controlDir, systemRoot]) {
    fs.mkdirSync(folder, { recursive: true });
  }

  const file = path.join(root, 'sandbox.json');
  const userEnvironmentFile = path.join(root, 'user-environment.json');
  fs.writeFileSync(file, JSON.stringify({
    home,
    localAppData,
    appData,
    programFiles,
    userEnvironment: userEnvironmentFile,
    systemRoot,
    // Every HTTPS call of the app goes to the hub's copy of the internet under its own host (https://H/P → <hub>net/H/P).
    urls: { ...(options.hubUrl ? { 'https://': `${options.hubUrl}net/` } : {}), ...options.urls },
    blockOtherUrls: true,
    programs: { ...absolutePrograms(bin), ...(options.remote ? remotePrograms(bin) : {}), ...options.programs },
  }, null, 2));

  const tools = [...new Set(options.tools ?? [])];
  const toolPath = tools.flatMap((tool) => toolLayout(tool, { programFiles, appData, localAppData, home }).path);
  const env = machineEnvironment({ home, localAppData, appData, temp, bin, xdgData, file }, toolPath, options.hubUrl);
  return {
    root, home, localAppData, appData, programFiles, temp, bin, dataDir, controlDir, file, userEnvironmentFile, tools,
    env: options.remote ? remoteEnvironment(env, root) : env,
  };
}

/**
 * The programs the client starts by absolute path (macOS: /usr/bin/osascript, /usr/bin/security), mapped to the
 * sandbox's stand-ins that installShellTools copies into `bin`. Clients that find theirs on PATH map none.
 */
function absolutePrograms(bin: string): Record<string, string> {
  return Object.fromEntries(Object.entries(CLIENT.shellTools.absolute).map(([real, name]) => [real, path.join(bin, name)]));
}
