-- This Neovim's folders for the backend: the global working folder and every tab page's (getcwd(-1, tab)), full and
-- without duplicates, and the events that change them.
local paths = require('agents_tray.core.paths')

local M = {}

--- The folders, global first: `os` spells them (on Windows `\` separators, as the backend writes folders).
function M.folders(os)
  local candidates = { vim.fn.getcwd(-1, -1) }
  for tab = 1, vim.fn.tabpagenr('$') do
    candidates[#candidates + 1] = vim.fn.getcwd(-1, tab)
  end
  local folders = {}
  for _, candidate in ipairs(candidates) do
    if candidate ~= '' then
      local full = paths.full(candidate, os)
      if not paths.contains(folders, full, os) then
        folders = vim.list_extend(vim.list_slice(folders, 1), { full })
      end
    end
  end
  return folders
end

--- { folders(), on_changed(listener) -> unsubscribe }: the listener runs after a working folder or the tab pages
--- changed (DirChanged, TabNew, TabClosed); the helper reports the list only when it differs.
function M.new(os, augroup)
  return {
    folders = function()
      return M.folders(os)
    end,
    on_changed = function(listener)
      local id = vim.api.nvim_create_autocmd({ 'DirChanged', 'TabNew', 'TabClosed' }, {
        group = augroup,
        desc = 'Agents Tray: report the folders open in Neovim',
        callback = function()
          listener()
        end,
      })
      return function()
        pcall(vim.api.nvim_del_autocmd, id)
      end
    end,
  }
end

return M
