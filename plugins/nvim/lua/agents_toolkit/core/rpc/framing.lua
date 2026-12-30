-- Lines on the channel: `\n` ends a line, a `\r` before it is dropped, empty lines are skipped. Lua strings are bytes,
-- so a UTF-8 character split across two reads simply waits in the pending bytes until its line is complete.
local json = require('agents_toolkit.core.json')

local M = {}

local NEWLINE = '\n'
local CARRIAGE_RETURN = 13

--- A decoder for one connection: decoder.push(chunk) returns the lines `chunk` completed, or nil and an error text when
--- a line grows past `max_line_bytes` (the connection should end then).
function M.decoder(max_line_bytes)
  local pending = ''
  local too_long = string.format('A line is longer than %d bytes.', max_line_bytes)

  local function push(chunk)
    local data = pending .. chunk
    local lines = {}
    local start = 1
    while true do
      local newline = data:find(NEWLINE, start, true)
      if newline == nil then
        break
      end
      local stop = newline - 1
      if stop >= start and data:byte(stop) == CARRIAGE_RETURN then
        stop = stop - 1
      end
      if stop - start + 1 > max_line_bytes then
        return nil, too_long
      end
      if stop >= start then
        lines[#lines + 1] = data:sub(start, stop)
      end
      start = newline + 1
    end
    pending = data:sub(start)
    if #pending > max_line_bytes then
      return nil, too_long
    end
    return lines
  end

  return { push = push }
end

--- A message as one line of the channel.
function M.encode_line(message)
  return json.encode(message) .. NEWLINE
end

return M
