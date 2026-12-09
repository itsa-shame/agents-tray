-- Agents Tray Launcher: starts the tray's coding agents in a terminal tab of this Neovim.
-- See :help agents-tray. The work is in lua/agents_tray/; this file only defines the command and starts the helper.
if vim.g.loaded_agents_tray ~= nil then
  return
end
vim.g.loaded_agents_tray = true

if vim.fn.has('nvim-0.10') ~= 1 then
  vim.notify('Agents Tray Launcher needs Neovim 0.10 or newer; it stays off.', vim.log.levels.WARN)
  return
end

vim.api.nvim_create_user_command('AgentsTrayLog', function()
  require('agents_tray').show_log()
end, { desc = 'Agents Tray: show what the launcher did' })

require('agents_tray.autostart').install(function()
  require('agents_tray').start()
end)
