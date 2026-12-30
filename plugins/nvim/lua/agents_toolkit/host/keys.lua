-- The plugin's keys under LazyVim's <leader>a (AI) group, in a group of their own: <leader>aT, "Agents Toolkit". LazyVim's
-- AI extras (avante, claudecode, copilot-chat, sidekick, ...) use <leader>a with a, b, C, c, d, e, f, h, m, n, p, q, r,
-- s, t, v and x; the capital T is free. setup({ keys = false }) leaves them out.
local M = {}

M.GROUP = '<leader>aT'

--- The keys: { lhs, action name, description }.
M.KEYS = {
  { M.GROUP .. 't', 'toggle', 'Toggle agents' },
  { M.GROUP .. 'p', 'pick', 'Pick an agent' },
  { M.GROUP .. 'l', 'log', 'Agents Toolkit log' },
}

--- Maps the keys (normal mode) to `actions[name]()` and names the groups for which-key when it is there.
--- Returns a function that removes them.
function M.install(actions)
  for _, key in ipairs(M.KEYS) do
    vim.keymap.set('n', key[1], function()
      actions[key[2]]()
    end, { desc = key[3], silent = true })
  end
  local ok, which_key = pcall(require, 'which-key')
  if ok and type(which_key) == 'table' and type(which_key.add) == 'function' then
    pcall(which_key.add, {
      { '<leader>a', group = 'ai' },
      { M.GROUP, group = 'agents toolkit' },
    })
  end
  return function()
    for _, key in ipairs(M.KEYS) do
      pcall(vim.keymap.del, 'n', key[1])
    end
  end
end

return M
