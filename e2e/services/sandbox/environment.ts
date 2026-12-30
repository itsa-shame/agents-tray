import * as fs from 'node:fs';
import * as path from 'node:path';
import { isWindows } from '../../helpers/paths';
import { hostGit, serverPackagesFolder } from '../remote/remote-tools';
import type { Sandbox } from './sandbox';

/** Variables of the real environment a GUI process needs to start on this OS; everything else is left out. */
const PASSED_THROUGH: readonly string[] = isWindows
  ? ['SystemRoot', 'SystemDrive', 'windir', 'ComSpec', 'PATHEXT', 'NUMBER_OF_PROCESSORS', 'PROCESSOR_ARCHITECTURE',
    'OS', 'ProgramData', 'ProgramFiles', 'ProgramFiles(x86)', 'ProgramW6432', 'CommonProgramFiles',
    'CommonProgramFiles(x86)', 'CommonProgramW6432', 'PUBLIC', 'USERNAME', 'USERDOMAIN', 'DOTNET_ROOT']
  : ['DISPLAY', 'WAYLAND_DISPLAY', 'XDG_RUNTIME_DIR', 'DBUS_SESSION_BUS_ADDRESS', 'XDG_CURRENT_DESKTOP',
    'XDG_SESSION_TYPE', 'XDG_SESSION_DESKTOP', 'LANG', 'LC_ALL', 'USER', 'LOGNAME', 'SHELL', 'DOTNET_ROOT',
    // X11 needs its authority file wherever HOME points; GTK's renderer choice for displays without a GPU (Xvfb).
    'XAUTHORITY', 'GDK_BACKEND', 'GSK_RENDERER', 'LIBGL_ALWAYS_SOFTWARE'];

const PATH_SEPARATOR = isWindows ? ';' : ':';

/** The sandbox's folders the machine environment points at. */
export interface EnvironmentFolders {
  readonly home: string;
  readonly localAppData: string;
  readonly appData: string;
  readonly temp: string;
  readonly bin: string;
  readonly xdgData: string;
  /** sandbox.json (AGENTS_TOOLKIT_SANDBOX). */
  readonly file: string;
}

/**
 * The sandbox's machine environment, built from scratch: the few system variables a GUI process needs, the sandbox's
 * folders, PATH of `bin`, the tools' folders and the system folders, AGENTS_TOOLKIT_SANDBOX and AGENTS_TOOLKIT_HUB.
 */
export function machineEnvironment(folders: EnvironmentFolders, toolPath: readonly string[],
  hubUrl: string | undefined): Record<string, string> {
  const env: Record<string, string> = {};
  for (const name of PASSED_THROUGH) {
    const value = process.env[name];
    if (value !== undefined) env[name] = value;
  }

  env.AGENTS_TOOLKIT_SANDBOX = folders.file;
  if (hubUrl) env.AGENTS_TOOLKIT_HUB = hubUrl;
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

/**
 * A remote-agents sandbox's environment (docs/testing/harness/remote.md): the server part's archives for the backend
 * (AGENTS_TOOLKIT_SERVER_PACKAGES, the product's own variable), and on Windows git's folder on PATH (the folder mappings
 * run git; macOS and Linux have it in /usr/bin).
 */
export function remoteEnvironment(env: Record<string, string>, root: string): Record<string, string> {
  const [bin, ...rest] = env.PATH.split(PATH_SEPARATOR);
  return {
    ...env,
    AGENTS_TOOLKIT_SERVER_PACKAGES: serverPackagesFolder(root),
    PATH: isWindows ? [bin, path.dirname(hostGit()), ...rest].join(PATH_SEPARATOR) : env.PATH,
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
  const entries = (variables.Path ?? '').split(PATH_SEPARATOR).filter((entry) => entry.length > 0);
  if (entries.some((entry) => path.resolve(entry) === path.resolve(folder))) return;
  fs.writeFileSync(sandbox.userEnvironmentFile,
    JSON.stringify({ ...variables, Path: [...entries, folder].join(PATH_SEPARATOR) }));
}

/**
 * The environment a process started now gets, as one a person starts from the desktop: the sandbox's machine
 * environment with the user's variables over it, the user's Path after the machine's PATH.
 */
export function processEnv(sandbox: Sandbox): Record<string, string> {
  const { Path: userPath, ...variables } = userEnvironment(sandbox);
  const machine = sandbox.env.PATH.split(PATH_SEPARATOR);
  const extra = (userPath ?? '').split(PATH_SEPARATOR).filter((entry) => entry.length > 0 && !machine.includes(entry));
  return { ...sandbox.env, ...variables, PATH: [...machine, ...extra].join(PATH_SEPARATOR) };
}
