-- What the tray may ask the plugin to run: its own CLI with `run`, nothing else, so a message on the channel cannot make
-- Neovim run another program. The same rule as the VS Code extension and the JetBrains plugin.
local constants = require('agents_tray.core.constants')
local paths = require('agents_tray.core.paths')

local M = {}

--- Whether `command` is the tray's CLI with `run`: an absolute path whose name is `agents-tray-cli` or
--- `agents-tray-cli.exe` (any case), then `run`.
function M.is_tray_run(command, os)
  local program, verb = command[1], command[2]
  if type(program) ~= 'string' or verb ~= constants.CLI_RUN_VERB then
    return false
  end
  return paths.is_absolute(program, os) and constants.CLI_NAMES[paths.lower(paths.basename(program, os))] == true
end

return M
