-- :AgentsToolkitLog: the log in a scratch window at the bottom (shown again, refreshed, when it is already open).
local M = {}

M.BUFFER_NAME = 'agents-toolkit://log'

local function find_buffer()
  for _, buf in ipairs(vim.api.nvim_list_bufs()) do
    if vim.api.nvim_buf_get_name(buf) == M.BUFFER_NAME then
      return buf
    end
  end
  return nil
end

local function new_buffer()
  local buf = vim.api.nvim_create_buf(false, true)
  vim.bo[buf].bufhidden = 'wipe'
  vim.api.nvim_buf_set_name(buf, M.BUFFER_NAME)
  return buf
end

--- Shows `lines` (the log, oldest first) and puts the cursor on the last one.
function M.show(lines)
  local buf = find_buffer() or new_buffer()
  local text = #lines > 0 and lines or { '(nothing logged yet)' }
  vim.bo[buf].modifiable = true
  vim.api.nvim_buf_set_lines(buf, 0, -1, false, text)
  vim.bo[buf].modifiable = false
  vim.bo[buf].modified = false

  local win = vim.fn.win_findbuf(buf)[1]
  if win == nil then
    vim.cmd('botright split')
    win = vim.api.nvim_get_current_win()
    vim.api.nvim_win_set_buf(win, buf)
  end
  vim.api.nvim_set_current_win(win)
  vim.api.nvim_win_set_cursor(win, { #text, 0 })
  return buf
end

return M
