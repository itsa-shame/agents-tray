-- This Neovim's folders for the backend (host/tabs.lua: working folders and project roots) and the events that change
-- them: a working folder, the tab pages, the buffer a window shows (its root), an LSP that attached (roots follow it).
local tabs = require('agents_toolkit.host.tabs')

local M = {}

local EVENTS = { 'DirChanged', 'TabNew', 'TabClosed', 'BufEnter', 'WinEnter', 'LspAttach' }

--- { folders(), on_changed(listener) -> unsubscribe }; `root(buf)` gives a buffer's project root. The helper reports
--- the list only when it differs.
function M.new(os, augroup, root)
  return {
    folders = function()
      return tabs.folders(os, root)
    end,
    on_changed = function(listener)
      local id = vim.api.nvim_create_autocmd(EVENTS, {
        group = augroup,
        desc = 'Agents Toolkit: report the folders open in Neovim',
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
