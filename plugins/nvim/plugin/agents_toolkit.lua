-- Agents Toolkit Launcher: starts the tray's coding agents in Snacks terminals of LazyVim.
-- See :help agents-toolkit. The work is in lua/agents_toolkit/; this file only defines the commands and starts the helper.
if vim.g.loaded_agents_toolkit ~= nil then
  return
end
vim.g.loaded_agents_toolkit = true

if vim.fn.has('nvim-0.10') ~= 1 then
  vim.notify('Agents Toolkit Launcher needs Neovim 0.10 or newer; it stays off.', vim.log.levels.WARN)
  return
end

local commands = {
  AgentsToolkitLog = { 'show_log', 'Agents Toolkit: show what the launcher did' },
  AgentsToolkitPick = { 'pick', 'Agents Toolkit: pick one of this Neovim\'s agents' },
  AgentsToolkitToggle = { 'toggle', 'Agents Toolkit: hide or show the agents' },
}
for name, command in pairs(commands) do
  vim.api.nvim_create_user_command(name, function()
    require('agents_toolkit')[command[1]]()
  end, { desc = command[2] })
end

require('agents_toolkit.autostart').install(function()
  require('agents_toolkit').start()
end, function(reason)
  require('agents_toolkit').unsupported(reason)
end)
