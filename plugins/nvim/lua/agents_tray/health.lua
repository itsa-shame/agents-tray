-- :checkhealth agents_tray: the Neovim version, the plugin's version, the channel and whether it is attached.
local M = {}

local MIN_VERSION = 'nvim-0.10'

local function report_connection(status)
  local health = vim.health
  if status.state == 'attached' then
    local welcome = type(status.welcome) == 'table' and status.welcome or {}
    health.ok(string.format('Connected to the Agents Tray backend (pid %s, build %s).', tostring(welcome.pid),
      tostring(welcome.build)))
  elseif status.state == 'connecting' then
    health.warn('Not connected: ' .. (status.problem or 'connecting') .. '.',
      { 'Start Agents Tray on this computer, or update it.', 'See :AgentsTrayLog for what happened.' })
  elseif status.state == 'refused' then
    health.error('The Agents Tray backend refused this plugin\'s protocol.',
      { 'Update Agents Tray, or the plugin in Agents Tray\'s Settings > Launch > Method, then restart Neovim.' })
  else
    health.warn('Stopped.')
  end
end

local function report_not_started()
  local decision = require('agents_tray.autostart').last_decision()
  local reasons = {
    off = 'g:agents_tray_autostart is false.',
    nested = 'this Neovim runs inside another Neovim\'s terminal ($NVIM is set); the outer one connects.',
    ['wait-ui'] = 'this Neovim has no UI yet; it connects when one attaches.',
  }
  vim.health.warn('Not started: ' .. (reasons[decision] or 'the plugin was not loaded at startup.'))
end

function M.check()
  local health = vim.health
  local version = require('agents_tray.version')
  health.start('Agents Tray Launcher')

  local nvim = require('agents_tray').ide_version()
  if vim.fn.has(MIN_VERSION) == 1 then
    health.ok('Neovim ' .. nvim .. ' (0.10 or newer is needed).')
  else
    health.error('Neovim ' .. nvim .. ' is too old: the plugin needs 0.10 or newer.')
  end
  health.info(string.format('Plugin %s, protocol %d.', version.plugin, version.protocol))

  local status = require('agents_tray').status()
  if not status.started then
    report_not_started()
    return
  end
  health.info('Data folder: ' .. status.data)
  health.info('Channel: ' .. status.endpoint)
  report_connection(status)
  health.info('Folders: ' .. table.concat(status.folders, ', '))
  local names = vim.tbl_map(function(terminal)
    return string.format('%s (launch %s)', terminal.title, terminal.launch)
  end, status.terminals)
  health.info(#names == 0 and 'No agent terminals.' or ('Agent terminals: ' .. table.concat(names, ', ')))
end

return M
