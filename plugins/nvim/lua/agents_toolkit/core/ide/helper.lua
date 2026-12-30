-- The helper's side of a connection: what it says when it attaches, what it answers, what it reports.
--
-- options = {
--   pid, plugin_version, ide_version, os,
--   host = {                       -- this Neovim's agent terminals (host/terminal.lua; a fake in tests)
--     open(open) -> terminal,      -- opens and shows the tab of an ide.open; raises when it cannot
--     focus(terminal) -> boolean,  -- shows it (a new tab when no window shows it)
--     close(terminal),             -- stops its job and closes it
--     on_closed(listener(terminal)) -> unsubscribe,  -- its process ended or the user closed it
--     unsaved_buffers() -> string[],
--     ready() -> boolean,          -- (optional) false while Neovim shows a prompt: ide.open waits for it
--   },
--   workspace = { folders() -> string[], on_changed(listener) -> unsubscribe },
--   logger, clock,                 -- clock: { set_timeout(callback, ms) -> { dispose() } }
--   quit(),                        -- quits Neovim (:qa); raises when Neovim stays
--   notify_user(text, level),      -- tells the user (vim.notify)
-- }
local constants = require('agents_toolkit.core.constants')
local errors = require('agents_toolkit.core.rpc.errors')
local open_launch = require('agents_toolkit.core.ide.open_launch')
local params = require('agents_toolkit.core.ide.params')
local peer_module = require('agents_toolkit.core.rpc.peer')
local registry_module = require('agents_toolkit.core.ide.registry')
local version = require('agents_toolkit.version')

local M = {}

local methods = constants.methods
local levels = vim.log.levels

--- How many unsaved buffers a message names before it says "and N more".
local UNSAVED_NAMES_SHOWN = 5

--- How long ide.open waits for a prompt ("Press ENTER", a confirmation) to go before it opens anyway (the backend
--- waits 30 s for the answer), and how often it looks.
M.OPEN_WAIT_MS = 25 * 1000
M.OPEN_POLL_MS = 100

local function same_list(a, b)
  return table.concat(a, '\n') == table.concat(b, '\n')
end

local function describe_unsaved(names)
  local shown = vim.list_slice(names, 1, UNSAVED_NAMES_SHOWN)
  local more = #names - #shown
  local list = table.concat(shown, ', ') .. (more > 0 and string.format(' and %d more', more) or '')
  local count = #names == 1 and '1 buffer has' or string.format('%d buffers have', #names)
  return string.format('%s unsaved changes (%s)', count, list)
end

function M.new(options)
  local host, workspace, logger = options.host, options.workspace, options.logger
  local registry = registry_module.new()
  local current = nil -- the attached peer
  local reported = nil -- the folders the backend knows (the attach's, then each ide.folders)

  local function notify(method, payload)
    if current ~= nil then
      current.notify(method, payload)
    end
  end

  local function report_folders()
    if current == nil then
      return
    end
    local now = workspace.folders()
    if reported ~= nil and same_list(now, reported) then
      return
    end
    reported = now
    notify(methods.folders, { folders = now })
  end

  local function report_closed(id)
    notify(methods.tab_closed, { launch = id })
  end

  local function closed(terminal)
    for _, id in ipairs(registry.remove(terminal)) do
      logger.info('The tab of launch ' .. id .. ' closed.')
      report_closed(id)
    end
  end

  local subscriptions = { workspace.on_changed(report_folders), host.on_closed(closed) }

  local function tell(text, level)
    if level == levels.ERROR then
      logger.error(text)
    else
      logger.warn(text)
    end
    options.notify_user(text, level)
  end

  --- ide.close after its answer: the agent's tab goes, then Neovim quits unless a buffer has unsaved changes.
  local function close_window(launch)
    logger.info('Launch ' .. launch .. ' was stopped: closing its tab and quitting Neovim.')
    local terminal = registry.terminal_of(launch)
    if terminal ~= nil then
      host.close(terminal)
    end
    local unsaved = host.unsaved_buffers()
    if #unsaved > 0 then
      tell('Agents Toolkit stopped the agent. Neovim stays open: ' .. describe_unsaved(unsaved) .. '.', levels.WARN)
      return
    end
    local ok, err = pcall(options.quit)
    if not ok then
      tell('Agents Toolkit stopped the agent, but Neovim did not quit: ' .. errors.describe(err), levels.WARN)
    end
  end

  local function open_now(raw)
    local result = open_launch.open(raw, {
      os = options.os,
      registry = registry,
      folders = workspace.folders,
      start = function(open)
        local terminal = host.open(open)
        registry.add(open.launch, terminal)
        return terminal
      end,
      show = host.focus,
    })
    if result.opened then
      logger.info('Opened a terminal for launch ' .. tostring(raw.launch) .. '.')
    elseif result.reason == constants.open_reasons.folder_not_open then
      logger.info(result.message)
    else
      tell('Agents Toolkit: the agent did not start. ' .. result.message, levels.ERROR)
    end
    return peer_module.reply(result)
  end

  local function ready()
    return host.ready == nil or host.ready()
  end

  --- ide.open: at once, or, while Neovim shows a prompt, once it is gone (the window and the agent's terminal then get
  --- the layout they keep), at the latest after OPEN_WAIT_MS.
  local function serve_open(raw)
    if ready() then
      return open_now(raw)
    end
    logger.info('A prompt is up: the agent opens once it is answered.')
    local asked_on = current
    return peer_module.later(function(respond)
      local waited = 0
      local function check()
        if current ~= asked_on then
          logger.info('The connection ended while the agent waited for the prompt; it does not open.')
          return
        end
        if ready() or waited >= M.OPEN_WAIT_MS then
          respond(open_now(raw))
          return
        end
        waited = waited + M.OPEN_POLL_MS
        options.clock.set_timeout(check, M.OPEN_POLL_MS)
      end
      options.clock.set_timeout(check, M.OPEN_POLL_MS)
    end)
  end

  local function serve_focus(raw)
    local terminal = registry.terminal_of(params.launch_of(raw))
    if terminal == nil then
      return peer_module.reply({ shown = false })
    end
    local ok, shown = pcall(host.focus, terminal)
    if not ok then
      logger.error('The agent tab could not be shown: ' .. errors.describe(shown))
    end
    return peer_module.reply({ shown = ok and shown == true })
  end

  local function serve_close(raw)
    local launch = params.launch_of(raw)
    if not registry.knows(launch) then
      return peer_module.reply({ closing = false })
    end
    return peer_module.reply({ closing = true }, function()
      close_window(launch)
    end)
  end

  local helper = { launches = registry }

  --- Registers the answers to ide.open, ide.focus and ide.close on a new connection.
  function helper.configure(peer)
    peer.on_request(methods.open, serve_open)
    peer.on_request(methods.focus, serve_focus)
    peer.on_request(methods.close, serve_close)
  end

  --- `ide.attach`'s parameters.
  function helper.attach_params()
    return {
      protocol = version.protocol,
      app = constants.APP_ID,
      pid = options.pid,
      plugin = options.plugin_version,
      ide = options.ide_version,
      folders = workspace.folders(),
      launches = registry.ids(),
    }
  end

  --- The connection attached with `sent` (notifications go to it from now on), or ended (nil). Folders or tabs that
  --- changed while the attach was on its way are reported at once.
  function helper.attached(peer, sent)
    current = peer
    if peer == nil or sent == nil then
      reported = nil
      return
    end
    reported = sent.folders
    report_folders()
    for _, id in ipairs(sent.launches) do
      if not registry.knows(id) then
        report_closed(id)
      end
    end
  end

  function helper.dispose()
    current = nil
    for _, unsubscribe in ipairs(subscriptions) do
      unsubscribe()
    end
  end

  return helper
end

return M
