-- Traika Launcher: starts the tray's coding agents in Snacks terminals of LazyVim.
-- See :help traika. The work is in lua/traika/; this file only defines the commands and starts the helper.
if vim.g.loaded_traika ~= nil then
  return
end
vim.g.loaded_traika = true

if vim.fn.has('nvim-0.10') ~= 1 then
  vim.notify('Traika Launcher needs Neovim 0.10 or newer; it stays off.', vim.log.levels.WARN)
  return
end

local commands = {
  TraikaLog = { 'show_log', 'Traika: show what the launcher did' },
  TraikaPick = { 'pick', 'Traika: pick one of this Neovim\'s agents' },
  TraikaToggle = { 'toggle', 'Traika: hide or show the agents' },
}
for name, command in pairs(commands) do
  vim.api.nvim_create_user_command(name, function()
    require('traika')[command[1]]()
  end, { desc = command[2] })
end

require('traika.autostart').install(function()
  require('traika').start()
end, function(reason)
  require('traika').unsupported(reason)
end)
