-- Agents Toolkit Launcher: the loader. Agents Toolkit installs a copy of this file as
--   <stdpath("data")>/site/plugin/agents-toolkit-launcher.lua
-- beside the plugin's package, which it copies to
--   <stdpath("data")>/site/pack/agents-toolkit/start/agents-toolkit-launcher/
-- Neovim sources the plugin/ files of every 'runtimepath' entry at startup, and <stdpath("data")>/site is one of them,
-- also after lazy.nvim resets 'runtimepath'. lazy.nvim also resets 'packpath', so the start package alone would never
-- load there. This file adds the package to 'runtimepath' (when it is not there yet) and sources its entry. In plain
-- Neovim it runs before the start packages load; the package's own plugin/agents_toolkit.lua then finds the plugin loaded.
-- It needs Neovim 0.10 or newer (the entry says so on older ones) and does nothing when the package is missing.
if vim.g.loaded_agents_toolkit ~= nil then
  return
end

local package = vim.fn.stdpath('data') .. '/site/pack/agents-toolkit/start/agents-toolkit-launcher'
local entry = package .. '/plugin/agents_toolkit.lua'
if vim.fn.filereadable(entry) == 0 then
  return
end

--- A folder as 'runtimepath' entries are compared: `/` separators, no trailing one, case aside on Windows.
local function comparable(path)
  local text = path:gsub('\\', '/'):gsub('/+$', '')
  return vim.fn.has('win32') == 1 and text:lower() or text
end

local wanted = comparable(package)
local present = false
for _, path in ipairs(vim.opt.runtimepath:get()) do
  if comparable(path) == wanted then
    present = true
    break
  end
end
if not present then
  vim.opt.runtimepath:append(package)
end

vim.cmd.source(vim.fn.fnameescape(entry))
