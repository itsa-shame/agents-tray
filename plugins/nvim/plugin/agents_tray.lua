-- Agents Tray Launcher: starts the tray's coding agents in Snacks terminals of LazyVim.
-- See :help agents-tray. The work is in lua/agents_tray/; this file only defines the commands and starts the helper.
if vim.g.loaded_agents_tray ~= nil then
  return
end
vim.g.loaded_agents_tray = true

if vim.fn.has('nvim-0.10') ~= 1 then
  vim.notify('Agents Tray Launcher needs Neovim 0.10 or newer; it stays off.', vim.log.levels.WARN)
  return
end

local commands = {
  AgentsTrayLog = { 'show_log', 'Agents Tray: show what the launcher did' },
  AgentsTrayPick = { 'pick', 'Agents Tray: pick one of this Neovim\'s agents' },
  AgentsTrayToggle = { 'toggle', 'Agents Tray: hide or show the agents' },
}
for name, command in pairs(commands) do
  vim.api.nvim_create_user_command(name, function()
    require('agents_tray')[command[1]]()
  end, { desc = command[2] })
end

require('agents_tray.autostart').install(function()
  require('agents_tray').start()
end, function(reason)
  require('agents_tray').unsupported(reason)
end)
