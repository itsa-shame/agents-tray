import * as crypto from 'node:crypto';
import * as fs from 'node:fs';
import * as os from 'node:os';
import * as path from 'node:path';
import { isMac, isWindows } from './paths';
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
}

/** Variables of the real environment a GUI process needs to start on this OS; everything else is left out. */
const PASSED_THROUGH: readonly string[] = isWindows
  ? ['SystemRoot', 'SystemDrive', 'windir', 'ComSpec', 'PATHEXT', 'NUMBER_OF_PROCESSORS', 'PROCESSOR_ARCHITECTURE',
    'OS', 'ProgramData', 'ProgramFiles', 'ProgramFiles(x86)', 'ProgramW6432', 'CommonProgramFiles',
    'CommonProgramFiles(x86)', 'CommonProgramW6432', 'PUBLIC', 'USERNAME', 'USERDOMAIN', 'DOTNET_ROOT']
  : ['DISPLAY', 'WAYLAND_DISPLAY', 'XDG_RUNTIME_DIR', 'DBUS_SESSION_BUS_ADDRESS', 'XDG_CURRENT_DESKTOP',
    'XDG_SESSION_TYPE', 'XDG_SESSION_DESKTOP', 'LANG', 'LC_ALL', 'USER', 'LOGNAME', 'SHELL', 'DOTNET_ROOT',
    // X11 needs its authority file wherever HOME points; GTK's renderer choice for displays without a GPU (Xvfb).
    'XAUTHORITY', 'GDK_BACKEND', 'GSK_RENDERER', 'LIBGL_ALWAYS_SOFTWARE'];

/** Root of every sandbox of this run: short, so Unix socket paths stay under the platform's limit. */
/**
 * Where this run's sandboxes go. On macOS the real /tmp (/private/tmp: processes see real paths) rather than the
 * per-user temp folder (/var/folders/…/T), with short names: a Unix socket's path is limited to 104 bytes there, and the
 * app's instance socket lies deep in the sandbox's data folder (…/home/Library/Application Support/AgentsTray/instance).
 */
const runRoot = isMac
  ? path.join(fs.realpathSync('/tmp'), 'at-e2e', `${process.pid.toString(36)}${Date.now().toString(36).slice(-4)}`)
  : path.join(os.tmpdir(), 'at-e2e', `${process.pid}-${Date.now().toString(36)}`);

/**
 * macOS' tools the app starts by absolute path, mapped to the sandbox's stand-ins (installShellTools copies them):
 * Terminal through osascript, the Keychain through security. Linux and Windows find theirs on PATH.
 */
export const MAC_TOOLS: Readonly<Record<string, string>> = { osascript: '/usr/bin/osascript', security: '/usr/bin/security' };

function macTools(bin: string): Record<string, string> {
  if (!isMac) return {};
  return Object.fromEntries(Object.entries(MAC_TOOLS).map(([name, real]) => [real, path.join(bin, name)]));
}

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
  const dataDir = isWindows
    ? path.join(localAppData, 'AgentsTray')
    : isMac
      ? path.join(home, 'Library', 'Application Support', 'AgentsTray')
      : path.join(xdgData, 'AgentsTray');
  for (const folder of [home, localAppData, appData, programFiles, temp, bin, controlDir, systemRoot]) {
    fs.mkdirSync(folder, { recursive: true });
  }

  const file = path.join(root, 'sandbox.json');
  const userEnvironmentFile = path.join(root, 'user-environment.json');
  const description = {
    home,
    localAppData,
    appData,
    programFiles,
    userEnvironment: userEnvironmentFile,
    systemRoot,
    // Every HTTPS call of the app goes to the hub's copy of the internet under its own host (https://H/P → <hub>net/H/P).
    urls: { ...(options.hubUrl ? { 'https://': `${options.hubUrl}net/` } : {}), ...options.urls },
    blockOtherUrls: true,
    programs: { ...macTools(bin), ...options.programs },
  };
  fs.writeFileSync(file, JSON.stringify(description, null, 2));

  const tools = [...new Set(options.tools ?? [])];
  const toolPath = tools.flatMap((tool) => toolLayout(tool, { programFiles, appData, localAppData, home }).path);
  return {
    root, home, localAppData, appData, programFiles, temp, bin, dataDir, controlDir, file, userEnvironmentFile, tools,
    env: environment({ home, localAppData, appData, temp, bin, xdgData, file }, toolPath, options.hubUrl),
  };
}

/**
 * The user's own variables as the sandbox keeps them (user-environment.json, the stand-in for HKCU\Environment and the
 * shell profiles): what installers (`Path`) and the app's freeze (`AGY_CLI_DISABLE_AUTO_UPDATE`) wrote.
 */
export function userEnvironment(sandbox: Sandbox): Record<string, string> {
  if (!fs.existsSync(sandbox.userEnvironmentFile)) return {};
  const text = fs.readFileSync(sandbox.userEnvironmentFile, 'utf8').replace(/^\uFEFF/, '');
  return text.trim().length === 0 ? {} : JSON.parse(text) as Record<string, string>;
}

/** Puts a folder on the user's Path, as an installer does (new processes see it; running ones do not). */
export function addToUserPath(sandbox: Sandbox, folder: string): void {
  const variables = userEnvironment(sandbox);
  const separator = isWindows ? ';' : ':';
  const entries = (variables.Path ?? '').split(separator).filter((entry) => entry.length > 0);
  if (entries.some((entry) => path.resolve(entry) === path.resolve(folder))) return;
  fs.writeFileSync(sandbox.userEnvironmentFile, JSON.stringify({ ...variables, Path: [...entries, folder].join(separator) }));
}

/**
 * The environment a process started now gets, as one a person starts from the desktop: the sandbox's machine
 * environment with the user's variables over it, the user's Path after the machine's PATH.
 */
export function processEnv(sandbox: Sandbox): Record<string, string> {
  const { Path: userPath, ...variables } = userEnvironment(sandbox);
  const separator = isWindows ? ';' : ':';
  const machine = sandbox.env.PATH.split(separator);
  const extra = (userPath ?? '').split(separator).filter((entry) => entry.length > 0 && !machine.includes(entry));
  return { ...sandbox.env, ...variables, PATH: [...machine, ...extra].join(separator) };
}

function environment(folders: {
  home: string; localAppData: string; appData: string; temp: string; bin: string; xdgData: string; file: string;
}, toolPath: readonly string[], hubUrl: string | undefined): Record<string, string> {
  const env: Record<string, string> = {};
  for (const name of PASSED_THROUGH) {
    const value = process.env[name];
    if (value !== undefined) env[name] = value;
  }

  env.AGENTS_TRAY_SANDBOX = folders.file;
  if (hubUrl) env.AGENTS_TRAY_HUB = hubUrl;
  env.HOME = folders.home;
  env.TEMP = folders.temp;
  env.TMP = folders.temp;
  env.TMPDIR = folders.temp;
  if (isWindows) {
    const systemRoot = process.env.SystemRoot ?? 'C:\\Windows';
    env.USERPROFILE = folders.home;
    env.LOCALAPPDATA = folders.localAppData;
    env.APPDATA = folders.appData;
    env.PATH = [folders.bin, ...toolPath, path.join(systemRoot, 'System32'), systemRoot,
      path.join(systemRoot, 'System32', 'Wbem'), path.join(systemRoot, 'System32', 'WindowsPowerShell', 'v1.0')].join(';');
  } else {
    env.XDG_DATA_HOME = folders.xdgData;
    env.XDG_CONFIG_HOME = path.join(folders.home, '.config');
    env.XDG_CACHE_HOME = path.join(folders.home, '.cache');
    env.PATH = [folders.bin, ...toolPath, '/usr/bin', '/bin', '/usr/sbin', '/sbin'].join(':');
  }

  return env;
}
