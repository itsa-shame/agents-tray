// The contract's numbers and names (docs/protocol/ide-helpers.md) and the extension's own settings.

/** The version of the helper contract this build speaks (`ide.attach` `protocol`). */
export const PROTOCOL_VERSION = 1;

/** The helper's methods and notifications. */
export const Methods = {
  attach: 'ide.attach',
  folders: 'ide.folders',
  tabClosed: 'ide.tabClosed',
  open: 'ide.open',
  focus: 'ide.focus',
  close: 'ide.close',
} as const;

/** Why `ide.open` did not open a tab. */
export const OpenReasons = {
  folderNotOpen: 'folderNotOpen',
  refused: 'refused',
  failed: 'failed',
} as const;
export type OpenReason = (typeof OpenReasons)[keyof typeof OpenReasons];

/** No backend, or the connection was lost: try again after this. */
export const RECONNECT_DELAY_MS = 2000;

/** The backend answered `ide.attach` with an error other than a refused protocol (an older backend): try again later. */
export const ATTACH_ERROR_RETRY_MS = 30 * 1000;

/** How long `ide.attach` may take to be answered. */
export const ATTACH_TIMEOUT_MS = 10 * 1000;

/** The longest line the channel carries; a longer one ends the connection. */
export const MAX_LINE_BYTES = 32 * 1024 * 1024;

/** The tab's title when `ide.open` gives none. */
export const DEFAULT_TITLE = 'Agent';

/** The terminal tab's icon (a codicon). */
export const TERMINAL_ICON = 'hubot';

/** The output channel's name. */
export const LOG_CHANNEL = 'Agents Toolkit Launcher';

/** The environment variable that overrides the tray's data folder. */
export const DATA_FOLDER_ENV = 'AGENTS_TOOLKIT_DATA';

/** The tray's data folder's own name, under the per-OS base folder. */
export const DATA_FOLDER_NAME = 'AgentsToolkit';

/** The data folder's name until 0.13.0: one an older version made is used further, its pipes under this name too. */
export const OLD_DATA_FOLDER_NAME = 'AgentsTray';

/** The backend's instance folder under the data folder (its lock and channel). */
export const BACKEND_FOLDER_NAME = 'backend';

/** The backend's Unix domain socket in its instance folder (macOS, Linux). */
export const BACKEND_SOCKET_NAME = 'backend.sock';

/** The Windows named pipe: `\\.\pipe\AgentsToolkit-<16 hex>`. */
export const PIPE_FOLDER = '\\\\.\\pipe\\';
export const PIPE_NAME_PREFIX = 'AgentsToolkit-';
export const PIPE_HASH_BYTES = 8;

/** The names of the tray's CLI: the only program `ide.open` may run. */
export const CLI_NAMES: ReadonlySet<string> = new Set(['agents-toolkit-cli', 'agents-toolkit-cli.exe']);

/** The CLI's verb `ide.open` must use. */
export const CLI_RUN_VERB = 'run';

/** A launch id: 32 lower-case hex digits. */
export const LAUNCH_ID_PATTERN = /^[0-9a-f]{32}$/;

/** The command that closes this window. */
export const CLOSE_WINDOW_COMMAND = 'workbench.action.closeWindow';

/**
 * Names another command to run instead of closing the window: only the integration tests set it, so they can check
 * `ide.close` without ending their own run. Only VS Code's environment can set it.
 */
export const CLOSE_COMMAND_ENV = 'AGENTS_TOOLKIT_TEST_CLOSE_COMMAND';

/**
 * Showing a new terminal again while the window settles (a first start: welcome page, trust prompt, layout restore).
 * Each delay re-shows it once; window focus, granted trust and the process start re-show it once each; after the
 * window nothing more happens, and nothing at all once the user picked another terminal or typed into this one.
 */
export const REVEAL_RETRY_DELAYS_MS: readonly number[] = [1000, 3000];
export const REVEAL_WINDOW_MS = 30 * 1000;
