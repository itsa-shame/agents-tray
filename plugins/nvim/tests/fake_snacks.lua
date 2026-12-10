-- A stand-in for Snacks (snacks.nvim e620d01, "stable") with the API the plugin uses: Snacks.terminal.open(cmd, opts)
-- returning a snacks.win (buf, win, show, hide, focus, close, valid, buf_valid, win_valid), Snacks.terminal.list(),
-- Snacks.picker.pick(opts). Terminals get real windows at the bottom (a second one beside the first, as Snacks stacks
-- them) and real scratch buffers, but no process: job_of(buf) gives a made-up job id.
local M = {}

function M.new()
  local fake = { opened = {}, pickers = {}, calls = {}, panels = {}, fail_next = false }
  local next_job = 800000

  local function note(text)
    fake.calls[#fake.calls + 1] = text
  end

  local Win = {}
  Win.__index = Win

  function Win:buf_valid()
    return self.buf ~= nil and vim.api.nvim_buf_is_valid(self.buf)
  end

  function Win:win_valid()
    return self.win ~= nil and vim.api.nvim_win_is_valid(self.win)
  end

  function Win:valid()
    return self:win_valid() and self:buf_valid() and vim.api.nvim_win_get_buf(self.win) == self.buf
  end

  local function bottom_windows()
    return vim.tbl_filter(function(win)
      return vim.w[win].fake_snacks == true
    end, vim.api.nvim_tabpage_list_wins(0))
  end

  function Win:show()
    if self:valid() then
      return self
    end
    local stack = bottom_windows()
    if #stack > 0 then
      vim.api.nvim_win_call(stack[#stack], function()
        vim.cmd('belowright vertical sbuffer ' .. self.buf)
        self.win = vim.api.nvim_get_current_win()
      end)
    else
      vim.cmd('botright sbuffer ' .. self.buf)
      self.win = vim.api.nvim_get_current_win()
      vim.api.nvim_win_set_height(self.win, 8)
    end
    vim.w[self.win].fake_snacks = true
    vim.api.nvim_set_current_win(self.win)
    note('show ' .. self.buf)
    return self
  end

  function Win:hide()
    note('hide ' .. tostring(self.buf))
    if self:win_valid() then
      vim.api.nvim_win_close(self.win, true)
    end
    self.win = nil
    return self
  end

  function Win:focus()
    note('focus ' .. tostring(self.buf))
    if self:valid() then
      vim.api.nvim_set_current_win(self.win)
    end
  end

  function Win:close()
    note('close ' .. tostring(self.buf))
    local win, buf = self.win, self.buf
    self.win, self.buf = nil, nil
    if win ~= nil and vim.api.nvim_win_is_valid(win) then
      pcall(vim.api.nvim_win_close, win, true)
    end
    if buf ~= nil and vim.api.nvim_buf_is_valid(buf) then
      pcall(vim.api.nvim_buf_delete, buf, { force = true })
    end
  end

  fake.terminal = {
    open = function(cmd, opts)
      opts = opts or {}
      local buf = vim.api.nvim_create_buf(false, true)
      vim.b[buf].snacks_terminal = { cmd = cmd, id = opts.count or 1, cwd = opts.cwd }
      if not fake.fail_next then
        next_job = next_job + 1
        vim.b[buf].fake_job = next_job
      end
      fake.fail_next = false
      local panel = setmetatable({ buf = buf, cmd = cmd, opts = opts }, Win)
      fake.panels[#fake.panels + 1] = panel
      fake.opened[#fake.opened + 1] = { cmd = cmd, opts = opts, tab = vim.api.nvim_get_current_tabpage(), panel = panel }
      panel:show()
      return panel
    end,
    list = function()
      return vim.tbl_filter(function(panel)
        return panel:buf_valid()
      end, fake.panels)
    end,
  }

  fake.picker = {
    pick = function(opts)
      local picker = { opts = opts, closed = false, refreshed = 0 }
      function picker:close()
        self.closed = true
      end
      function picker:refresh()
        self.refreshed = self.refreshed + 1
      end
      fake.pickers[#fake.pickers + 1] = picker
      return picker
    end,
  }

  --- The made-up job of a fake terminal's buffer.
  function fake.job_of(buf)
    return vim.api.nvim_buf_is_valid(buf) and vim.b[buf].fake_job or nil
  end

  return fake
end

return M
