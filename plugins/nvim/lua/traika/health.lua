-- :checkhealth traika: Neovim, LazyVim and Snacks, the plugin's version, the channel and whether it is attached.
local M = {}

local MIN_VERSION = 'nvim-0.10'

local function report_connection(status)
  local health = vim.health
  if status.state == 'attached' then
    local welcome = type(status.welcome) == 'table' and status.welcome or {}
    health.ok(string.format('Connected to the Traika backend (pid %s, build %s).', tostring(welcome.pid),
      tostring(welcome.build)))
  elseif status.state == 'connecting' then
    health.warn('Not connected: ' .. (status.problem or 'connecting') .. '.',
      { 'Start Traika on this computer, or update it.', 'See :TraikaLog for what happened.' })
  elseif status.state == 'refused' then
    health.error('The Traika backend refused this plugin\'s protocol.',
      { 'Update Traika, or the plugin in Traika\'s Settings > Launch > Method, then restart Neovim.' })
  else
    health.warn('Stopped.')
  end
end

local function report_requirements()
  local health = vim.health
  local lazyvim = require('traika.host.lazyvim')
  if lazyvim.lazyvim() ~= nil then
    health.ok('LazyVim is here.')
  else
    health.error('This is not LazyVim: the plugin works in LazyVim only and stays off.',
      { 'Traika offers the plugin for a LazyVim configuration (Settings > Launch > Method: LazyVim).' })
  end
  if lazyvim.snacks() ~= nil then
    health.ok('Snacks (snacks.nvim) with its terminal is here.')
  else
    health.error('Snacks (snacks.nvim) with its terminal is not available: agents open as Snacks terminals.')
  end
end

local function report_not_started(status)
  local decision = require('traika.autostart').last_decision()
  local reasons = {
    off = 'g:traika_autostart is false.',
    nested = 'this Neovim runs inside another Neovim\'s terminal ($NVIM is set); the outer one connects.',
    ['wait-very-lazy'] = 'LazyVim is not ready yet (User VeryLazy has not fired: no UI?).',
    ['wait-ui'] = 'this Neovim has no UI yet; it connects when one attaches.',
    ['no-lazyvim'] = 'this is not LazyVim' .. (status.unsupported and (' (' .. status.unsupported .. ')') or '') .. '.',
  }
  vim.health.warn('Not started: ' .. (reasons[decision] or 'the plugin was not loaded at startup.'))
end

function M.check()
  local health = vim.health
  local version = require('traika.version')
  health.start('Traika Launcher')

  local nvim = require('traika').ide_version()
  if vim.fn.has(MIN_VERSION) == 1 then
    health.ok('Neovim ' .. nvim .. ' (0.10 or newer is needed).')
  else
    health.error('Neovim ' .. nvim .. ' is too old: the plugin needs 0.10 or newer.')
  end
  health.info(string.format('Plugin %s, protocol %d.', version.plugin, version.protocol))
  report_requirements()

  local status = require('traika').status()
  if not status.started then
    report_not_started(status)
    return
  end
  health.info('Data folder: ' .. status.data)
  health.info('Channel: ' .. status.endpoint)
  report_connection(status)
  health.info('Folders (working folders and project roots): ' .. table.concat(status.folders, ', '))
  local names = vim.tbl_map(function(terminal)
    return string.format('%s (launch %s)', terminal.title, terminal.launch)
  end, status.terminals)
  health.info(#names == 0 and 'No agents.' or ('Agents: ' .. table.concat(names, ', ')))
  health.info(status.keys and 'Keys: <leader>aT (t toggle, p pick, l log).' or 'Keys: off (setup({ keys = false })).')
end

return M
