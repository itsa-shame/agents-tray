-- What the plugin needs of LazyVim: LazyVim itself (its project root) and Snacks (its terminals and picker). The plugin
-- works in LazyVim only; without it, it stays off and says why in :checkhealth and the log.
local M = {}

--- Snacks with its terminal module, or nil.
function M.snacks()
  local snacks = rawget(_G, 'Snacks')
  if type(snacks) ~= 'table' then
    local ok, loaded = pcall(require, 'snacks')
    snacks = ok and type(loaded) == 'table' and loaded or nil
  end
  if snacks == nil then
    return nil
  end
  local ok, terminal = pcall(function()
    return snacks.terminal
  end)
  if not ok or type(terminal) ~= 'table' or type(terminal.open) ~= 'function' then
    return nil
  end
  return snacks
end

--- LazyVim's util module (the global LazyVim), or nil.
function M.lazyvim()
  local lazyvim = rawget(_G, 'LazyVim')
  if type(lazyvim) ~= 'table' then
    return nil
  end
  return lazyvim
end

--- Whether the plugin can work here; else false and why.
function M.check()
  if M.lazyvim() == nil then
    return false, 'this is not LazyVim (no LazyVim global)'
  end
  if M.snacks() == nil then
    return false, 'Snacks (snacks.nvim) with its terminal is not available'
  end
  return true
end

--- The project root LazyVim gives a buffer (LazyVim.root.get), or nil.
function M.root(buf)
  local lazyvim = M.lazyvim()
  local root = lazyvim and lazyvim.root
  if root == nil then
    return nil
  end
  local ok, value = pcall(function()
    if type(root) == 'table' and type(root.get) == 'function' then
      return root.get({ buf = buf })
    end
    return root({ buf = buf })
  end)
  return ok and type(value) == 'string' and value ~= '' and value or nil
end

--- Whether lazy.nvim has fired User VeryLazy already (or is not there to fire it).
function M.very_lazy_done()
  return vim.g.did_very_lazy == true or package.loaded['lazy'] == nil
end

return M
