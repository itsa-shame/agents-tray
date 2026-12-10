-- The real time and timers (libuv), firing on Neovim's main loop. Tests use a fake clock instead.
local M = {}

--- { now(), set_timeout(callback, ms) -> { dispose() } }.
M.system = {
  now = function()
    return vim.uv.now()
  end,
  set_timeout = function(callback, ms)
    local timer = vim.uv.new_timer()
    local cancelled = false
    local function close()
      if not timer:is_closing() then
        timer:stop()
        timer:close()
      end
    end
    timer:start(ms, 0, function()
      close()
      vim.schedule(function()
        if not cancelled then
          callback()
        end
      end)
    end)
    return {
      dispose = function()
        cancelled = true
        close()
      end,
    }
  end,
}

return M
