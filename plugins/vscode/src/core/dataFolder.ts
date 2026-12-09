import { BACKEND_FOLDER_NAME, DATA_FOLDER_ENV, DATA_FOLDER_NAME } from './constants';
import { pathFor } from './paths';

/** What the data folder depends on: the environment, the OS and the home folder. */
export interface DataFolderSource {
  readonly env: Readonly<Record<string, string | undefined>>;
  readonly platform: NodeJS.Platform;
  readonly homedir: string;
}

/**
 * The tray's data folder: AGENTS_TRAY_DATA when set, else `%LOCALAPPDATA%\AgentsTray` (Windows),
 * `~/Library/Application Support/AgentsTray` (macOS), `$XDG_DATA_HOME/AgentsTray` when that is absolute, else
 * `~/.local/share/AgentsTray` (Linux and the rest); the backend's AppPaths.
 */
export function dataFolder({ env, platform, homedir }: DataFolderSource): string {
  const override = env[DATA_FOLDER_ENV];
  if (override) return override;

  const paths = pathFor(platform);
  if (platform === 'win32') {
    return paths.join(env.LOCALAPPDATA || paths.join(homedir, 'AppData', 'Local'), DATA_FOLDER_NAME);
  }
  if (platform === 'darwin') return paths.join(homedir, 'Library', 'Application Support', DATA_FOLDER_NAME);

  const xdg = env.XDG_DATA_HOME;
  const base = xdg && paths.isAbsolute(xdg) ? xdg : paths.join(homedir, '.local', 'share');
  return paths.join(base, DATA_FOLDER_NAME);
}

/** `<data>/backend`: the backend's instance folder, which names its channel. */
export function backendFolder(data: string, platform: NodeJS.Platform): string {
  return pathFor(platform).join(data, BACKEND_FOLDER_NAME);
}
