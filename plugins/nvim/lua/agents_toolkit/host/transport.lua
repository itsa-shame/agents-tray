-- The backend's channel through libuv: a pipe handle connects to a Windows named pipe as well as to a Unix domain
-- socket. Reads and write completions come on libuv's callbacks and are handed to Neovim's main loop, in order.
local constants = require('agents_toolkit.core.constants')
local framing = require('agents_toolkit.core.rpc.framing')

local M = {}

local function listener_set()
  local listeners = {}
  return {
    add = function(listener)
      listeners = vim.list_extend(vim.list_slice(listeners, 1), { listener })
      return function()
        listeners = vim.tbl_filter(function(known)
          return known ~= listener
        end, listeners)
      end
    end,
    fire = function(...)
      for _, listener in ipairs(vim.list_slice(listeners, 1)) do
        listener(...)
      end
    end,
  }
end

--- A connected pipe handle as a line transport (see core/rpc/peer.lua): UTF-8 lines both ways, the channel's limit.
function M.wrap(pipe, max_line_bytes)
  local decoder = framing.decoder(max_line_bytes or constants.MAX_LINE_BYTES)
  local lines, closes = listener_set(), listener_set()
  local closed = false

  local function finish(err)
    if closed then
      return
    end
    closed = true
    pcall(pipe.read_stop, pipe)
    if not pipe:is_closing() then
      pipe:close()
    end
    closes.fire(err)
  end

  local function received(err, chunk)
    if closed then
      return
    end
    if err ~= nil then
      finish(err)
      return
    end
    if chunk == nil then
      finish(nil) -- the other end closed
      return
    end
    local complete, too_long = decoder.push(chunk)
    if complete == nil then
      finish(too_long)
      return
    end
    for _, line in ipairs(complete) do
      lines.fire(line)
    end
  end

  pipe:read_start(function(err, chunk)
    vim.schedule(function()
      received(err, chunk)
    end)
  end)

  return {
    send = function(line, on_done)
      if closed then
        on_done('The connection is closed.')
        return
      end
      local request, err = pipe:write(line, function(write_err)
        vim.schedule(function()
          on_done(write_err)
        end)
      end)
      if request == nil then
        vim.schedule(function()
          on_done(err or 'The write failed.')
        end)
      end
    end,
    on_line = lines.add,
    on_close = closes.add,
    close = function()
      finish(nil)
    end,
  }
end

--- Connects to the backend's channel; callback(err) when nothing listens there, else callback(nil, transport).
function M.connect(endpoint, callback)
  local pipe = vim.uv.new_pipe(false)
  local function failed(err)
    if not pipe:is_closing() then
      pipe:close()
    end
    callback(err)
  end
  local request, err = pipe:connect(endpoint, function(connect_err)
    vim.schedule(function()
      if connect_err ~= nil then
        failed(connect_err)
        return
      end
      callback(nil, M.wrap(pipe))
    end)
  end)
  if request == nil then
    vim.schedule(function()
      failed(err or 'The connection could not start.')
    end)
  end
end

return M
