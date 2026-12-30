-- One end of a JSON-RPC 2.0 connection: requests and notifications both ways, integer ids counting up, answers matched
-- by id, a timeout per request, error answers for unknown methods and unreadable lines. When the connection ends,
-- every request still waiting fails with a 'closed' error.
--
-- The transport: { send(line, on_done(err)), on_line(listener) -> unsubscribe, on_close(listener(err)) -> unsubscribe,
-- close() }. The clock: { set_timeout(callback, ms) -> { dispose() } }. The logger: { info, warn, error }.
local errors = require('agents_toolkit.core.rpc.errors')
local framing = require('agents_toolkit.core.rpc.framing')
local json = require('agents_toolkit.core.json')
local message = require('agents_toolkit.core.rpc.message')

local M = {}

--- A request handler's answer, and what to do once that answer was written (e.g. stop a job and quit).
function M.reply(result, after_send)
  return { result = result, after_send = after_send }
end

--- An answer that comes later: `start(respond)` runs now and calls respond(M.reply(...)) once (or raises for an
--- error answer when it calls respond).
function M.later(start)
  return { later = start }
end

local function error_body_of(err)
  if errors.is(err, 'rpc') then
    return { code = err.code, message = err.message, data = err.data }
  end
  return { code = errors.codes.internal_error, message = errors.describe(err) }
end

local function without(map, key)
  local copy = {}
  for known, value in pairs(map) do
    if known ~= key then
      copy[known] = value
    end
  end
  return copy
end

local function with(map, key, value)
  return vim.tbl_extend('force', map, { [key] = value })
end

--- A new peer on `transport`.
function M.new(transport, clock, logger)
  local self = {
    next_id = 1,
    pending = {},
    request_handlers = {},
    notification_handlers = {},
    close_listeners = {},
    closed = false,
  }
  local unsubscribe = {}

  local function send(msg, on_done)
    if self.closed then
      on_done(errors.closed())
      return
    end
    transport.send(framing.encode_line(msg), on_done)
  end

  local function send_quietly(msg, on_sent)
    send(msg, function(err)
      if err ~= nil then
        logger.warn('Could not write to the backend: ' .. errors.describe(err))
      elseif on_sent ~= nil then
        on_sent()
      end
    end)
    return not self.closed
  end

  --- Takes a waiting request out (its timer stopped); nil when there was none.
  local function settle(id)
    local waiting = self.pending[id]
    if waiting == nil then
      return nil
    end
    self.pending = without(self.pending, id)
    waiting.timer.dispose()
    return waiting
  end

  local function closed_by(err)
    if self.closed then
      return
    end
    self.closed = true
    for _, stop in ipairs(unsubscribe) do
      stop()
    end
    local waiting, listeners = self.pending, self.close_listeners
    self.pending, self.close_listeners = {}, {}
    local reason = err ~= nil and ('The connection closed: ' .. errors.describe(err)) or nil
    for _, request in pairs(waiting) do
      request.timer.dispose()
      request.callback(errors.closed(reason))
    end
    for _, listener in ipairs(listeners) do
      listener(err)
    end
  end

  local function serve(id, method, params)
    local handler = self.request_handlers[method]
    if handler == nil then
      local body = { code = errors.codes.method_not_found, message = 'No method ' .. method .. '.' }
      send_quietly(message.error(id, body))
      return
    end
    local function failed(err)
      if not errors.is(err, 'rpc') then
        logger.error('Answering ' .. method .. ': ' .. errors.describe(err))
      end
      send_quietly(message.error(id, error_body_of(err)))
    end
    local function answered(answer)
      send_quietly(message.result(id, answer.result), function()
        if answer.after_send == nil then
          return
        end
        local done, err = pcall(answer.after_send)
        if not done then
          logger.error('After answering ' .. method .. ': ' .. errors.describe(err))
        end
      end)
    end
    local ok, answer = pcall(handler, params)
    if not ok then
      failed(answer)
    elseif answer.later ~= nil then
      local responded = false
      local started, err = pcall(answer.later, function(final)
        if not responded then
          responded = true
          answered(final)
        end
      end)
      if not started and not responded then
        responded = true
        failed(err)
      end
    else
      answered(answer)
    end
  end

  local function deliver(method, params)
    local handler = self.notification_handlers[method]
    if handler == nil then
      return -- a notification this build does not know: nothing to do
    end
    local ok, err = pcall(handler, params)
    if not ok then
      logger.error('Handling ' .. method .. ': ' .. errors.describe(err))
    end
  end

  local function unmatched(id)
    logger.warn('An answer for no waiting request (id ' .. tostring(id) .. ').')
  end

  local function receive(line)
    local msg = message.classify(line)
    if msg.kind == 'request' then
      serve(msg.id, msg.method, msg.params)
    elseif msg.kind == 'notification' then
      deliver(msg.method, msg.params)
    elseif msg.kind == 'result' then
      local waiting = settle(msg.id)
      if waiting == nil then
        unmatched(msg.id)
      else
        waiting.callback(nil, msg.result)
      end
    elseif msg.kind == 'error' then
      local waiting = msg.id ~= json.null and settle(msg.id) or nil
      if waiting ~= nil then
        waiting.callback(errors.rpc(msg.error.code, msg.error.message, msg.error.data))
      elseif msg.id == json.null then
        logger.warn('The backend reported an error: ' .. msg.error.message)
      else
        unmatched(msg.id)
      end
    else
      logger.warn('Unreadable message from the backend: ' .. msg.message)
      send_quietly(message.error(msg.id, { code = msg.code, message = msg.message }))
    end
  end

  unsubscribe = { transport.on_line(receive), transport.on_close(closed_by) }

  local peer = {}

  function peer.is_closed()
    return self.closed
  end

  --- Answers `method` with handler(params) -> M.reply(...); an error raised with errors.rpc(...) answers with it,
  --- anything else raised answers -32603.
  function peer.on_request(method, handler)
    self.request_handlers = with(self.request_handlers, method, handler)
  end

  function peer.on_notification(method, handler)
    self.notification_handlers = with(self.notification_handlers, method, handler)
  end

  --- Runs once the connection ended (on the next turn when it already has). Returns a function that unsubscribes.
  function peer.on_close(listener)
    if self.closed then
      vim.schedule(function()
        listener(nil)
      end)
      return function() end
    end
    self.close_listeners = vim.list_extend(vim.list_slice(self.close_listeners, 1), { listener })
    return function()
      self.close_listeners = vim.tbl_filter(function(known)
        return known ~= listener
      end, self.close_listeners)
    end
  end

  --- Sends a request; callback(err, result) once: the result, or an 'rpc', 'timeout' or 'closed' error.
  function peer.request(method, params, timeout_ms, callback)
    if self.closed then
      callback(errors.closed())
      return
    end
    local id = self.next_id
    self.next_id = id + 1
    local timer = clock.set_timeout(function()
      local waiting = settle(id)
      if waiting ~= nil then
        waiting.callback(errors.timeout(method, timeout_ms))
      end
    end, timeout_ms)
    self.pending = with(self.pending, id, { callback = callback, timer = timer })
    send(message.request(id, method, params), function(err)
      if err ~= nil then
        local waiting = settle(id)
        if waiting ~= nil then
          waiting.callback(errors.closed(errors.describe(err)))
        end
      end
    end)
  end

  --- Sends a notification; false when the connection is gone (the next attach carries the state).
  function peer.notify(method, params)
    return send_quietly(message.notification(method, params))
  end

  function peer.close()
    if self.closed then
      return
    end
    transport.close()
    closed_by(nil)
  end

  return peer
end

return M
