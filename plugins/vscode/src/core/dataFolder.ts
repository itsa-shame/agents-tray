import { BACKEND_FOLDER_NAME, DATA_FOLDER_ENV, DATA_FOLDER_NAME, OLD_DATA_FOLDER_NAME } from './constants';
import { pathFor } from './paths';

/** What the data folder depends on: the environment, the OS and the home folder. */
export interface DataFolderSource {
  readonly env: Readonly<Record<string, string | undefined>>;
  readonly platform: NodeJS.Platform;
  readonly homedir: string;
  /** Whether a folder is there. */
  readonly exists?: (folder: string) => boolean;
}

/**
 * The tray's data folder: AGENTS_TOOLKIT_DATA when set, else `%LOCALAPPDATA%\AgentsToolkit` (Windows),
 * `~/Library/Application Support/AgentsToolkit` (macOS), `$XDG_DATA_HOME/AgentsToolkit` when that is absolute, else
 * `~/.local/share/AgentsToolkit` (Linux and the rest); the backend's AppPaths. A folder an older version made
 * under its old name is used while there is no new one.
 */
export function dataFolder({ env, platform, homedir, exists = () => false }: DataFolderSource): string {
  const override = env[DATA_FOLDER_ENV];
  if (override) return override;

  const paths = pathFor(platform);
  const inPlace = (place: string): string => {
    const folder = paths.join(place, DATA_FOLDER_NAME);
    const old = paths.join(place, OLD_DATA_FOLDER_NAME);
    return !exists(folder) && exists(old) ? old : folder;
  };
  if (platform === 'win32') return inPlace(env.LOCALAPPDATA || paths.join(homedir, 'AppData', 'Local'));
  if (platform === 'darwin') return inPlace(paths.join(homedir, 'Library', 'Application Support'));

  const xdg = env.XDG_DATA_HOME;
  return inPlace(xdg && paths.isAbsolute(xdg) ? xdg : paths.join(homedir, '.local', 'share'));
}

/** `<data>/backend`: the backend's instance folder, which names its channel. */
export function backendFolder(data: string, platform: NodeJS.Platform): string {
  return pathFor(platform).join(data, BACKEND_FOLDER_NAME);
}
