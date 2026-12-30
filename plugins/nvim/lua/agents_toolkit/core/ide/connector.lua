-- Keeps this Neovim attached to the backend: connects, says `ide.attach`, and when there is no backend or the connection
-- ends, tries again every 2 s (logged once per outage, not every try). A backend that refuses the protocol
-- (`invalidArgument`) is logged once and not tried again until Neovim restarts; another error answer to the attach (an
-- older backend) is tried again after 30 s.
--
-- options = {
--   endpoint,                                  -- the channel, for the log
--   connect(callback(err, transport)),         -- opens a connection; err when nothing listens there
--   clock, logger,
--   helper = { configure(peer), attach_params(), attached(peer|nil, sent) },
--   on_refused(text),                          -- tells the user once that the backend refused this plugin
-- }
local constants = require('agents_toolkit.core.constants')
local errors = require('agents_toolkit.core.rpc.errors')
local peer_module = require('agents_toolkit.core.rpc.peer')
local version = require('agents_toolkit.version')

local M = {}

local function describe_welcome(welcome)
  if type(welcome) ~= 'table' then
    return ''
  end
  return string.format(' (pid %s, build %s)', tostring(welcome.pid), tostring(welcome.build))
end

--- Starts connecting; returns { state(), welcome(), problem(), dispose() }. state() is 'connecting', 'attached',
--- 'refused' or 'stopped'; welcome() is the attach's result while attached; problem() why it is not attached.
function M.start(options)
  local clock, logger, helper = options.clock, options.logger, options.helper
  local status = { state = 'connecting', welcome = nil, problem = nil }
  local stopped, quiet = false, false
  local peer, timer = nil, nil
  local session

  local function set_status(state, welcome, problem)
    status = { state = state, welcome = welcome, problem = problem }
  end

  local function again(delay)
    if stopped then
      return
    end
    timer = clock.set_timeout(function()
      timer = nil
      session()
    end, delay)
  end

  local function outage(text)
    set_status(status.state, nil, text)
    if not quiet then
      logger.info(string.format('%s; trying again every %d s.', text, constants.RECONNECT_DELAY_MS / 1000))
    end
    quiet = true
    again(constants.RECONNECT_DELAY_MS)
  end

  local function attach_failed(err)
    if errors.kind(err) == errors.INVALID_ARGUMENT_KIND then
      local text = string.format('The Agents Toolkit backend refused protocol %d (%s); this Neovim tries again only '
        .. 'after it restarts. Update Agents Toolkit or this plugin.', version.protocol, err.message)
      logger.error(text)
      set_status('refused', nil, text)
      options.on_refused(text)
    elseif errors.is(err, 'rpc') then
      local text = string.format('The backend did not accept ide.attach (%s); trying again in %d s', err.message,
        constants.ATTACH_ERROR_RETRY_MS / 1000)
      logger.warn(text .. '.')
      set_status('connecting', nil, text)
      again(constants.ATTACH_ERROR_RETRY_MS)
    else
      outage('ide.attach was not answered (' .. errors.describe(err) .. ')')
    end
  end

  local function attach(current)
    local attached = false
    current.on_close(function()
      if peer == current then
        peer = nil
      end
      if not attached then
        return -- the attach's callback handles a connection that ended before its answer
      end
      helper.attached(nil)
      if stopped then
        return
      end
      set_status('connecting')
      outage('The connection to the Agents Toolkit backend ended')
    end)
    helper.configure(current)
    local sent = helper.attach_params()
    current.request(constants.methods.attach, sent, constants.ATTACH_TIMEOUT_MS, function(err, welcome)
      if stopped then
        return
      end
      if err ~= nil then
        current.close()
        attach_failed(err)
        return
      end
      attached, quiet = true, false
      logger.info('Attached to the Agents Toolkit backend' .. describe_welcome(welcome) .. '.')
      set_status('attached', welcome)
      helper.attached(current, sent)
    end)
  end

  session = function()
    if stopped then
      return
    end
    options.connect(function(err, transport)
      if stopped then
        if transport ~= nil then
          transport.close()
        end
        return
      end
      if err ~= nil then
        outage(string.format('No Agents Toolkit backend at %s (%s)', options.endpoint, errors.describe(err)))
        return
      end
      peer = peer_module.new(transport, clock, logger)
      attach(peer)
    end)
  end

  session()

  return {
    state = function()
      return status.state
    end,
    welcome = function()
      return status.welcome
    end,
    problem = function()
      return status.problem
    end,
    dispose = function()
      if stopped then
        return
      end
      stopped = true
      if status.state ~= 'refused' then
        set_status('stopped', nil, status.problem)
      end
      if timer ~= nil then
        timer.dispose()
        timer = nil
      end
      if peer ~= nil then
        peer.close()
      end
    end,
  }
end

return M
