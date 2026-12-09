-- Agents Tray Launcher for Neovim: runs the tray's agents in a terminal tab of this Neovim.
-- The contract (docs/protocol/ide-helpers.md in the Agents Tray repository): the plugin connects to the tray backend's
-- local channel (a named pipe on Windows, a Unix socket elsewhere), says ide.attach with this Neovim's folders, and
-- serves the backend's ide.open (open an agent's terminal), ide.focus (show it) and ide.close (close it, quit Neovim);
-- it reports folder changes (ide.folders) and closed tabs (ide.tabClosed). This file wires Neovim and libuv into the
-- logic under core/.
local clock = require('agents_tray.host.clock')
local connector_module = require('agents_tray.core.ide.connector')
local constants = require('agents_tray.core.constants')
local data_folder = require('agents_tray.core.data_folder')
local endpoint_module = require('agents_tray.core.endpoint')
local helper_module = require('agents_tray.core.ide.helper')
local log = require('agents_tray.core.log')
local log_view = require('agents_tray.host.log_view')
local paths = require('agents_tray.core.paths')
local placement = require('agents_tray.core.placement')
local session = require('agents_tray.host.session')
local terminal = require('agents_tray.host.terminal')
local transport = require('agents_tray.host.transport')
local version = require('agents_tray.version')
local workspace_module = require('agents_tray.host.workspace')

local M = {}

local NOTIFY_TITLE = 'Agents Tray'

local state = {
  options = {},
  running = nil,
  logger = log.new(constants.LOG_LIMIT),
}

local function notify(text, level)
  vim.notify(text, level, { title = NOTIFY_TITLE })
end

--- Neovim's version as `ide.attach` `ide`: `0.11.4`, or `0.12.0-dev` for a development build.
function M.ide_version(v)
  local current = v or vim.version()
  local text = string.format('%d.%d.%d', current.major, current.minor, current.patch)
  if type(current.prerelease) == 'string' and current.prerelease ~= '' then
    return text .. '-' .. current.prerelease
  end
  return text
end

--- Options, kept for the next start and the next agent:
---   position = 'bottom' (default) | 'right' | 'tab': where an agent's terminal opens (core/placement.lua);
---   size = a fraction of the editor (default 0.4) or a number of lines (bottom) or columns (right).
--- For tests and special setups: quit (function: what ide.close runs instead of :qa), endpoint (string),
--- connect (function(endpoint, callback)), clock, notify (function(text, level)).
--- A wrong position or size is reported and replaced by its default.
function M.setup(options)
  state.options = vim.tbl_extend('force', state.options, options or {})
  local _, problems = placement.normalize(state.options)
  if #problems > 0 then
    local text = 'Agents Tray: ' .. table.concat(problems, '; ') .. '. The default is used.'
    state.logger.warn(text)
    local tell = state.options.notify or notify
    tell(text, vim.log.levels.WARN)
  end
end

--- Where agents' terminals open now: { position, size }.
function M.placement()
  return (placement.normalize(state.options))
end

--- The plugin's log (for :AgentsTrayLog and :checkhealth).
function M.logger()
  return state.logger
end

local function quit_neovim()
  vim.cmd('qa')
end

local function new_helper(os, options, parts)
  return helper_module.new({
    pid = vim.fn.getpid(),
    plugin_version = version.plugin,
    ide_version = M.ide_version(),
    os = os,
    host = parts.terminals,
    workspace = parts.workspace,
    logger = state.logger,
    quit = options.quit or quit_neovim,
    notify_user = parts.tell,
  })
end

local function start_connector(options, endpoint, helper, tell)
  local connect = options.connect or transport.connect
  state.logger.info(string.format('Connecting to the Agents Tray backend at %s as %s.', endpoint, constants.APP_ID))
  return connector_module.start({
    endpoint = endpoint,
    connect = function(callback)
      connect(endpoint, callback)
    end,
    clock = options.clock or clock.system,
    logger = state.logger,
    helper = helper,
    on_refused = function(text)
      tell(text, vim.log.levels.ERROR)
    end,
  })
end

local function build(options)
  local os = paths.current_os()
  local data = data_folder.current(os)
  local endpoint = options.endpoint or endpoint_module.for_folder(data_folder.backend_folder(data, os), os)
  local augroup = vim.api.nvim_create_augroup('agents_tray', { clear = true })
  local parts = {
    tell = options.notify or notify,
    terminals = terminal.new({ os = os, logger = state.logger, augroup = augroup, placement = M.placement }),
    workspace = workspace_module.new(os, augroup),
  }
  local helper = new_helper(os, options, parts)
  session.install(augroup, state.logger)
  return {
    os = os,
    data = data,
    endpoint = endpoint,
    augroup = augroup,
    terminals = parts.terminals,
    workspace = parts.workspace,
    helper = helper,
    connector = start_connector(options, endpoint, helper, parts.tell),
  }
end

--- Starts the helper (once): it keeps this Neovim attached to the backend until stop() or Neovim exits.
function M.start(options)
  if state.running ~= nil then
    return state.running
  end
  state.running = build(vim.tbl_extend('force', state.options, options or {}))
  vim.api.nvim_create_autocmd('VimLeavePre', {
    group = state.running.augroup,
    once = true,
    desc = 'Agents Tray: stop the agents and leave no terminal behind',
    callback = function()
      M.stop()
    end,
  })
  return state.running
end

--- Stops the helper: the agents' terminals close, the connection ends.
function M.stop()
  local running = state.running
  if running == nil then
    return
  end
  state.running = nil
  running.terminals.close_all()
  running.connector.dispose()
  running.helper.dispose()
  pcall(vim.api.nvim_del_augroup_by_id, running.augroup)
  state.logger.info('Stopped.')
end

--- Where the helper is, for :checkhealth and tests.
function M.status()
  local running = state.running
  if running == nil then
    return { started = false, state = 'not started', version = version.plugin }
  end
  return {
    started = true,
    state = running.connector.state(),
    welcome = running.connector.welcome(),
    problem = running.connector.problem(),
    endpoint = running.endpoint,
    data = running.data,
    version = version.plugin,
    launches = running.helper.launches.ids(),
    folders = running.workspace.folders(),
    terminals = running.terminals.terminals(),
  }
end

--- :AgentsTrayLog.
function M.show_log()
  return log_view.show(state.logger.lines())
end

return M
