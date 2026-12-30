-- Keeps agent terminals out of restored sessions. Neovim's default 'sessionoptions' has "terminal", and a session that
-- restores a `term://...` buffer runs its command again; Neovim has no SessionWritePre to drop a window before the
-- session is written. So:
--   1. an agent buffer is renamed `agents-toolkit://<title>` and its old `term://` name wiped (host/terminal.lua): a
--      session can only write `edit agents-toolkit://<title>`, which starts nothing;
--   2. it is unlisted, so a session's buffer list (`badd`) never holds it;
--   3. when such a name is read again (a session restoring it, or `:edit`), it becomes an empty, inert placeholder,
--      and after SessionLoadPost the placeholders' windows close and they are wiped: nothing of the agent comes back;
--   4. on VimLeavePre the agents' jobs stop and their buffers are wiped, so a session written after that holds none.
local constants = require('agents_toolkit.core.constants')

local M = {}

--- The placeholder's one line.
M.PLACEHOLDER_TEXT = 'Agents Toolkit: agent terminals are not restored. Start the agent again from Agents Toolkit.'

--- Whether a buffer name is one of the plugin's (`agents-toolkit://...`).
function M.is_agent_name(name)
  return type(name) == 'string' and name:sub(1, #constants.BUFFER_SCHEME) == constants.BUFFER_SCHEME
end

--- Turns a buffer being read under an `agents-toolkit://` name into an empty placeholder that never runs anything.
function M.make_placeholder(buf)
  vim.bo[buf].buftype = 'nofile'
  vim.bo[buf].bufhidden = 'wipe'
  vim.bo[buf].swapfile = false
  vim.bo[buf].buflisted = false
  vim.bo[buf].modifiable = true
  vim.api.nvim_buf_set_lines(buf, 0, -1, false, { M.PLACEHOLDER_TEXT })
  vim.bo[buf].modifiable = false
  vim.bo[buf].modified = false
  vim.b[buf].agents_toolkit_placeholder = true
end

--- Closes the windows of the placeholders (a window that is the last one shows another buffer) and wipes them.
--- Returns how many placeholders went.
function M.close_placeholders()
  local closed = 0
  for _, buf in ipairs(vim.api.nvim_list_bufs()) do
    if vim.api.nvim_buf_is_valid(buf) and vim.b[buf].agents_toolkit_placeholder == true then
      for _, win in ipairs(vim.fn.win_findbuf(buf)) do
        pcall(vim.api.nvim_win_close, win, true)
      end
      if vim.api.nvim_buf_is_valid(buf) then
        pcall(vim.api.nvim_buf_delete, buf, { force = true })
      end
      closed = closed + 1
    end
  end
  return closed
end

--- Installs the autocommands of point 3 (the placeholder, the cleanup after a session loaded).
function M.install(augroup, logger)
  vim.api.nvim_create_autocmd('BufReadCmd', {
    group = augroup,
    pattern = constants.BUFFER_SCHEME .. '*',
    desc = 'Agents Toolkit: agent terminals are never restored',
    callback = function(event)
      M.make_placeholder(event.buf)
      logger.info(event.match .. ' was opened again (a session?): agent terminals are not restored.')
    end,
  })
  -- A session ends with `doautoall SessionLoadPost`: once per loaded buffer, in an autocommand window where no window
  -- may close. So the cleanup runs once, after the session script.
  local scheduled = false
  vim.api.nvim_create_autocmd('SessionLoadPost', {
    group = augroup,
    desc = 'Agents Toolkit: close the agent terminals a session tried to restore',
    callback = function()
      if scheduled then
        return
      end
      scheduled = true
      vim.schedule(function()
        scheduled = false
        local closed = M.close_placeholders()
        if closed > 0 then
          logger.info(string.format('A session held %d agent terminal(s); they were not restored.', closed))
        end
      end)
    end,
  })
end

return M
