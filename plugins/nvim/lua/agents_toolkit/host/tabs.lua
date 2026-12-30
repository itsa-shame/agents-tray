-- This Neovim's tab pages and their folders: each tab page's working folder (getcwd(-1, tab)) and the project root of
-- its current window (LazyVim.root()). They are the folders the backend is told about and the ones that decide which
-- tab page an agent belongs to.
local paths = require('agents_toolkit.core.paths')
local placement = require('agents_toolkit.core.placement')

local M = {}

--- Every tab page as { id, folders, own } (see placement.choose_tab); `root(buf)` gives a buffer's project root.
function M.list(os, root)
  return vim.tbl_map(function(tab)
    local number = vim.api.nvim_tabpage_get_number(tab)
    local cwd = paths.full(vim.fn.getcwd(-1, number), os)
    local buf = vim.api.nvim_win_get_buf(vim.api.nvim_tabpage_get_win(tab))
    local project = root(buf)
    local folders, own = { cwd }, {}
    if vim.fn.haslocaldir(-1, number) == 1 then
      own[#own + 1] = cwd
    end
    if project ~= nil then
      local full = paths.full(project, os)
      folders[#folders + 1] = full
      own[#own + 1] = full
    end
    return { id = tab, folders = folders, own = own }
  end, vim.api.nvim_list_tabpages())
end

--- The folders of this Neovim, each once, global working folder first: what ide.attach and ide.folders send.
function M.folders(os, root)
  local candidates = { paths.full(vim.fn.getcwd(-1, -1), os) }
  for _, tab in ipairs(M.list(os, root)) do
    vim.list_extend(candidates, tab.folders)
  end
  local folders = {}
  for _, folder in ipairs(candidates) do
    if not paths.contains(folders, folder, os) then
      folders = vim.list_extend(vim.list_slice(folders, 1), { folder })
    end
  end
  return folders
end

--- The tab page an agent of `folder` belongs to.
function M.target(folder, os, root)
  return placement.choose_tab(M.list(os, root), vim.api.nvim_get_current_tabpage(), function(candidate)
    return paths.same(candidate, folder, os)
  end)
end

return M
