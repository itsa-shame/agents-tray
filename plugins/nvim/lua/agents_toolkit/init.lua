-- Agents Toolkit Launcher for LazyVim: runs the tray's agents in Snacks terminals of this Neovim.
-- The contract (docs/protocol/ide-helpers.md in the Agents Toolkit repository): the plugin connects to the tray backend's
-- local channel (a named pipe on Windows, a Unix socket elsewhere), says ide.attach with this Neovim's folders (working
-- folders and LazyVim project roots), and serves the backend's ide.open (open an agent's terminal), ide.focus (show
-- it) and ide.close (close it, quit Neovim); it reports folder changes (ide.folders) and closed tabs (ide.tabClosed).
-- This file wires Neovim, LazyVim, Snacks and libuv into the logic under core/.
local clock = require('agents_toolkit.host.clock')
local connector_module = require('agents_toolkit.core.ide.connector')
local constants = require('agents_toolkit.core.constants')
local data_folder = require('agents_toolkit.core.data_folder')
local endpoint_module = require('agents_toolkit.core.endpoint')
local helper_module = require('agents_toolkit.core.ide.helper')
local keys = require('agents_toolkit.host.keys')
local lazyvim = require('agents_toolkit.host.lazyvim')
local log = require('agents_toolkit.core.log')
local log_view = require('agents_toolkit.host.log_view')
local lualine = require('agents_toolkit.host.lualine')
local paths = require('agents_toolkit.core.paths')
local picker = require('agents_toolkit.host.picker')
local placement = require('agents_toolkit.core.placement')
local session = require('agents_toolkit.host.session')
local terminal = require('agents_toolkit.host.terminal')
local transport = require('agents_toolkit.host.transport')
local version = require('agents_toolkit.version')
local workspace_module = require('agents_toolkit.host.workspace')

local M = {}

local NOTIFY_TITLE = 'Agents Toolkit'
local LEVELS = vim.log.levels

local state = {
  options = {},
  running = nil,
  logger = log.new(constants.LOG_LIMIT),
  unsupported = nil, -- why the plugin is off (not LazyVim), once known
  told_unsupported = false,
}

local function notify(text, level)
  local tell = state.options.notify or function(message, at)
    vim.notify(message, at, { title = NOTIFY_TITLE })
  end
  tell(text, level)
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

--- Options, kept for the next start and the next agent (call it in your config; works later too):
---   position = Snacks' window position for agents: 'bottom' (default), 'top', 'left', 'right' or 'float';
---   size = a fraction of the editor (default 0.4) or a number of lines or columns;
---   keys = false: no <leader>aT keys;  lualine = false: no agents count in LazyVim's lualine.
--- For tests and special setups: quit (what ide.close runs instead of :qa), notify (instead of vim.notify),
--- endpoint, connect (function(endpoint, callback)), clock, snacks (function returning the Snacks module),
--- root (function(buf) giving a project root).
--- A wrong position or size is reported and replaced by its default.
function M.setup(options)
  state.options = vim.tbl_extend('force', state.options, options or {})
  local _, problems = placement.normalize(state.options)
  if #problems > 0 then
    local text = 'Agents Toolkit: ' .. table.concat(problems, '; ') .. '. The default is used.'
    state.logger.warn(text)
    notify(text, LEVELS.WARN)
  end
  local running = state.running
  if running ~= nil and state.options.keys == false and running.remove_keys ~= nil then
    running.remove_keys()
    running.remove_keys = nil
  end
  if running ~= nil and state.options.lualine == false then
    lualine.remove()
  end
end

--- Where agents' terminals open now: { position, size }.
function M.placement()
  return (placement.normalize(state.options))
end

--- The plugin's log (for :AgentsToolkitLog and :checkhealth).
function M.logger()
  return state.logger
end

--- Records once that this Neovim is not LazyVim, so the plugin stays off.
function M.unsupported(reason)
  if state.unsupported ~= nil then
    return
  end
  state.unsupported = reason
  state.logger.warn('Agents Toolkit Launcher works in LazyVim only and stays off: ' .. reason .. '.')
end

local function snacks()
  return (state.options.snacks or lazyvim.snacks)()
end

local function root(buf)
  return (state.options.root or lazyvim.root)(buf)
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
    clock = options.clock or clock.system,
    quit = options.quit or function()
      vim.cmd('qa')
    end,
    notify_user = notify,
  })
end

local function start_connector(options, endpoint, helper)
  local connect = options.connect or transport.connect
  state.logger.info(string.format('Connecting to the Agents Toolkit backend at %s as %s.', endpoint, constants.APP_ID))
  return connector_module.start({
    endpoint = endpoint,
    connect = function(callback)
      connect(endpoint, callback)
    end,
    clock = options.clock or clock.system,
    logger = state.logger,
    helper = helper,
    on_refused = function(text)
      notify(text, LEVELS.ERROR)
    end,
  })
end

local function build(options)
  local os = paths.current_os()
  local data = data_folder.current(os)
  local endpoint = options.endpoint or endpoint_module.for_folder(data_folder.backend_folder(data, os), os)
  local augroup = vim.api.nvim_create_augroup('agents_toolkit', { clear = true })
  local parts = {
    terminals = terminal.new({
      os = os, logger = state.logger, augroup = augroup, placement = M.placement, snacks = snacks, root = root,
    }),
    workspace = workspace_module.new(os, augroup, root),
  }
  local helper = new_helper(os, options, parts)
  session.install(augroup, state.logger)
  local running = {
    os = os,
    data = data,
    endpoint = endpoint,
    augroup = augroup,
    terminals = parts.terminals,
    workspace = parts.workspace,
    helper = helper,
    connector = start_connector(options, endpoint, helper),
  }
  if options.keys ~= false then
    running.remove_keys = keys.install({ toggle = M.toggle, pick = M.pick, log = M.show_log })
  end
  if options.lualine ~= false then
    lualine.install(M.count, augroup)
  end
  return running
end

--- Starts the helper (once), in LazyVim only: it keeps this Neovim attached to the backend until stop() or exit.
--- Returns nil (and logs why) when this is not LazyVim.
function M.start(options)
  if state.running ~= nil then
    return state.running
  end
  local supported, reason = lazyvim.check()
  if not supported and (state.options.snacks == nil or state.options.root == nil) then
    M.unsupported(reason)
    return nil
  end
  state.running = build(vim.tbl_extend('force', state.options, options or {}))
  vim.api.nvim_create_autocmd('VimLeavePre', {
    group = state.running.augroup,
    once = true,
    desc = 'Agents Toolkit: stop the agents and leave no terminal behind',
    callback = function()
      M.stop()
    end,
  })
  return state.running
end

--- Stops the helper: the agents' terminals close, the connection ends, the keys go.
function M.stop()
  local running = state.running
  if running == nil then
    return
  end
  state.running = nil
  running.terminals.close_all()
  running.connector.dispose()
  running.helper.dispose()
  if running.remove_keys then
    running.remove_keys()
  end
  pcall(vim.api.nvim_del_augroup_by_id, running.augroup)
  state.logger.info('Stopped.')
end

--- The running helper, or nil after telling the user (once) why the plugin is off.
local function running_or_tell()
  if state.running ~= nil then
    return state.running
  end
  if not state.told_unsupported then
    state.told_unsupported = true
    local why = state.unsupported or select(2, lazyvim.check()) or 'it has not started (no UI yet?)'
    notify('Agents Toolkit Launcher works in LazyVim only and is off: ' .. why .. '. See :checkhealth agents_toolkit.',
      LEVELS.WARN)
  end
  return nil
end

--- How many agents run in this Neovim.
function M.count()
  return state.running and #state.running.terminals.terminals() or 0
end

--- A lualine component: an icon and the number of agents running here, nothing when there are none.
function M.lualine()
  return lualine.component(M.count)
end

--- <leader>aTt / :AgentsToolkitToggle: hides the agents shown in this tab page, or shows the hidden ones.
function M.toggle()
  local running = running_or_tell()
  if running ~= nil and running.terminals.toggle() == 'none' then
    notify('No agents run in this Neovim.', LEVELS.INFO)
  end
end

--- <leader>aTp / :AgentsToolkitPick: a Snacks picker of this Neovim's agents.
function M.pick()
  local running = running_or_tell()
  if running == nil then
    return nil
  end
  return picker.open(snacks(), running.terminals)
end

--- Where the helper is, for :checkhealth and tests.
function M.status()
  local running = state.running
  if running == nil then
    return { started = false, state = 'not started', version = version.plugin, unsupported = state.unsupported }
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
    keys = running.remove_keys ~= nil,
  }
end

--- <leader>aTl / :AgentsToolkitLog.
function M.show_log()
  return log_view.show(state.logger.lines())
end

return M
