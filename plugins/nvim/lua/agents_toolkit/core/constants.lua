-- The contract's names and numbers (docs/protocol/ide-helpers.md in the Agents Toolkit repository) and the plugin's own.
local M = {}

--- This IDE's launch method code: `ide.attach` `app`.
M.APP_ID = 'neovim'

--- The helper's methods and notifications.
M.methods = {
  attach = 'ide.attach',
  folders = 'ide.folders',
  tab_closed = 'ide.tabClosed',
  open = 'ide.open',
  focus = 'ide.focus',
  close = 'ide.close',
}

--- Why `ide.open` did not open a tab.
M.open_reasons = {
  folder_not_open = 'folderNotOpen',
  refused = 'refused',
  failed = 'failed',
}

--- No backend, or the connection was lost: try again after this.
M.RECONNECT_DELAY_MS = 2000

--- The backend answered `ide.attach` with an error other than a refused protocol (an older backend): try again later.
M.ATTACH_ERROR_RETRY_MS = 30 * 1000

--- How long `ide.attach` may take to be answered.
M.ATTACH_TIMEOUT_MS = 10 * 1000

--- The longest line the channel carries; a longer one ends the connection.
M.MAX_LINE_BYTES = 32 * 1024 * 1024

--- The tab's title when `ide.open` gives none.
M.DEFAULT_TITLE = 'Agent'

--- Agent terminal buffers are named `agents-toolkit://<title>`: a URL-like name, so Neovim never takes it for a file, and a
--- session that restores it gets an empty buffer instead of running the command again (see host/session.lua).
M.BUFFER_SCHEME = 'agents-toolkit://'

--- How many log entries :AgentsToolkitLog keeps.
M.LOG_LIMIT = 500

--- The environment variable that overrides the tray's data folder.
M.DATA_FOLDER_ENV = 'AGENTS_TOOLKIT_DATA'

--- The tray's data folder's own name, under the per-OS base folder.
M.DATA_FOLDER_NAME = 'AgentsToolkit'

--- Its name until 0.13.0: a folder an older version made is used further, its pipes under this name too.
M.OLD_DATA_FOLDER_NAME = 'AgentsTray'

--- The backend's instance folder under the data folder (its lock and channel).
M.BACKEND_FOLDER_NAME = 'backend'

--- The backend's Unix domain socket in its instance folder (macOS, Linux).
M.BACKEND_SOCKET_NAME = 'backend.sock'

--- The Windows named pipe: `\\.\pipe\AgentsToolkit-<16 hex>`.
M.PIPE_FOLDER = '\\\\.\\pipe\\'
M.PIPE_NAME_PREFIX = 'AgentsToolkit-'
M.PIPE_HASH_HEX_DIGITS = 16

--- The names of the tray's CLI: the only program `ide.open` may run.
M.CLI_NAMES = { ['agents-toolkit-cli'] = true, ['agents-toolkit-cli.exe'] = true }

--- The CLI's verb `ide.open` must use.
M.CLI_RUN_VERB = 'run'

--- A launch id: 32 lower-case hex digits.
M.LAUNCH_ID_LENGTH = 32

return M
