-- In-memory stand-ins for the unit tests: a clock, a transport, a logger, a terminal host and a workspace.
local M = {}

--- A clock whose time moves only with advance(ms).
function M.clock()
  local now, timers = 0, {}
  local clock = {}

  function clock.now()
    return now
  end

  function clock.set_timeout(callback, ms)
    local timer = { at = now + ms, callback = callback, active = true, order = #timers + 1 }
    timers[#timers + 1] = timer
    return {
      dispose = function()
        timer.active = false
      end,
    }
  end

  local function next_due(limit)
    local due = nil
    for _, timer in ipairs(timers) do
      if timer.active and timer.at <= limit and (due == nil or timer.at < due.at) then
        due = timer
      end
    end
    return due
  end

  --- Moves the time on, firing the timers that fall due, in order.
  function clock.advance(ms)
    local target = now + ms
    local due = next_due(target)
    while due ~= nil do
      now = due.at
      due.active = false
      due.callback()
      due = next_due(target)
    end
    now = target
  end

  --- How many timers wait.
  function clock.pending()
    return #vim.tbl_filter(function(timer)
      return timer.active
    end, timers)
  end

  return clock
end

local function listeners()
  local list = {}
  return {
    add = function(listener)
      list[#list + 1] = listener
      return function()
        list = vim.tbl_filter(function(known)
          return known ~= listener
        end, list)
      end
    end,
    fire = function(...)
      for _, listener in ipairs(vim.list_slice(list, 1)) do
        listener(...)
      end
    end,
  }
end

--- A transport that records what is sent (each send succeeds at once unless `fail_sends`) and delivers what the test
--- gives receive(). `timeline` (optional) gets 'sent' entries, to check the order against other events.
function M.transport(timeline)
  local lines, closes = listeners(), listeners()
  local transport = { sent = {}, closed = false, fail_sends = false }

  function transport.send(line, on_done)
    if transport.closed or transport.fail_sends then
      on_done('The connection is closed.')
      return
    end
    transport.sent[#transport.sent + 1] = line
    if timeline ~= nil then
      local message = vim.json.decode(line)
      timeline[#timeline + 1] = 'sent ' .. (message.method or vim.json.encode(message.result or message.error))
    end
    on_done(nil)
  end

  transport.on_line = lines.add
  transport.on_close = closes.add

  function transport.close()
    if transport.closed then
      return
    end
    transport.closed = true
    closes.fire(nil)
  end

  --- Delivers a message (a table, encoded) or a raw line.
  function transport.receive(message)
    lines.fire(type(message) == 'string' and message or vim.json.encode(message))
  end

  --- The other end closed the connection.
  function transport.drop(err)
    if transport.closed then
      return
    end
    transport.closed = true
    closes.fire(err)
  end

  --- The sent messages, decoded.
  function transport.messages()
    return vim.tbl_map(function(line)
      assert(line:sub(-1) == '\n', 'a sent message does not end its line')
      return vim.json.decode(line)
    end, transport.sent)
  end

  function transport.last()
    local messages = transport.messages()
    return messages[#messages]
  end

  --- The sent messages of one method.
  function transport.of(method)
    return vim.tbl_filter(function(message)
      return message.method == method
    end, transport.messages())
  end

  return transport
end

--- A logger that keeps entries as 'LEVEL text'.
function M.logger()
  local logger = { entries = {} }
  for _, level in ipairs({ 'info', 'warn', 'error' }) do
    logger[level] = function(text)
      logger.entries[#logger.entries + 1] = level:upper() .. ' ' .. text
    end
  end
  function logger.has(part)
    for _, entry in ipairs(logger.entries) do
      if entry:find(part, 1, true) then
        return true
      end
    end
    return false
  end
  function logger.count(part)
    return #vim.tbl_filter(function(entry)
      return entry:find(part, 1, true) ~= nil
    end, logger.entries)
  end
  return logger
end

--- A terminal host: open/focus/close are recorded in `timeline`; exit(terminal) is a process that ended.
function M.host(timeline)
  local closed = listeners()
  local host = { opened = {}, unsaved = {}, focus_result = true, fail_open = nil, timeline = timeline or {} }

  local function note(text)
    host.timeline[#host.timeline + 1] = text
  end

  function host.open(open)
    if host.fail_open ~= nil then
      error(host.fail_open, 0)
    end
    local terminal = { launch = open.launch, open = open }
    host.opened[#host.opened + 1] = terminal
    note('open ' .. open.launch)
    return terminal
  end

  function host.focus(terminal)
    note('focus ' .. terminal.launch)
    return host.focus_result
  end

  function host.close(terminal)
    note('close ' .. terminal.launch)
    closed.fire(terminal)
  end

  function host.exit(terminal)
    closed.fire(terminal)
  end

  host.on_closed = closed.add

  function host.unsaved_buffers()
    note('unsaved?')
    return host.unsaved
  end

  return host
end

--- A workspace whose folders the test sets with set(list).
function M.workspace(folders)
  local changed = listeners()
  local workspace = { list = folders or {} }
  function workspace.folders()
    return vim.list_slice(workspace.list, 1)
  end
  workspace.on_changed = changed.add
  function workspace.set(list)
    workspace.list = list
    changed.fire()
  end
  return workspace
end

return M
