-- `ide.open`: the folder must be one of this Neovim's and the command the tray's CLI with `run`; then the terminal tab
-- opens (or, for a launch already open here, is shown again).
local constants = require('agents_toolkit.core.constants')
local errors = require('agents_toolkit.core.rpc.errors')
local params = require('agents_toolkit.core.ide.params')
local paths = require('agents_toolkit.core.paths')
local tray_run = require('agents_toolkit.core.ide.tray_run')

local M = {}

local reasons = constants.open_reasons

local function not_opened(reason, text)
  return { opened = false, reason = reason, message = text }
end

--- Handles `ide.open`'s parameters. `context` = {
---   os, cwd (optional, for relative folders),
---   registry,
---   folders(): this Neovim's folders,
---   start(open): opens, registers and shows the launch's terminal; raises when Neovim cannot,
---   show(terminal): shows a terminal it already runs,
--- }. Returns { opened = true } or { opened = false, reason, message }.
function M.open(raw, context)
  local open, refused = params.parse_open(raw)
  if open == nil then
    return not_opened(reasons.refused, 'The request was refused: ' .. refused .. '.')
  end
  if not paths.contains(context.folders(), open.folder, context.os, context.cwd) then
    return not_opened(reasons.folder_not_open, open.folder .. ' is not open in this Neovim.')
  end
  if not tray_run.is_tray_run(open.command, context.os) then
    return not_opened(reasons.refused, "The request was refused: its command is not the tray's CLI with run.")
  end

  local existing = context.registry.terminal_of(open.launch)
  if existing ~= nil then
    context.show(existing)
    return { opened = true }
  end

  local ok, err = pcall(context.start, open)
  if not ok then
    return not_opened(reasons.failed, 'The terminal did not open: ' .. errors.describe(err))
  end
  return { opened = true }
end

return M
