-- A Snacks picker of this Neovim's agents: title, folder, running or hidden. <CR> shows and focuses the agent;
-- <C-x> stops it (its terminal closes, the job ends, the tray hears ide.tabClosed as for any closed tab).
local M = {}

M.STOP_KEY = '<c-x>'

--- The picker's items for the agents (host terminals, oldest first); `visible(terminal)` says whether one shows.
function M.items(terminals, visible)
  return vim.tbl_map(function(terminal)
    local state = visible(terminal) and 'running' or 'hidden'
    return {
      text = terminal.title .. ' ' .. terminal.folder,
      title = terminal.title,
      folder = vim.fn.fnamemodify(terminal.folder, ':~'),
      state = state,
      terminal = terminal,
    }
  end, terminals)
end

--- How an item reads: its title, its folder, its state.
function M.format(item)
  return {
    { item.title, 'SnacksPickerLabel' },
    { '  ' },
    { item.folder, 'SnacksPickerDir' },
    { '  ' },
    { item.state, item.state == 'running' and 'DiagnosticOk' or 'Comment' },
  }
end

--- Opens the picker. `host` is the terminal host (terminals, visible, focus, close); `snacks` the Snacks module.
function M.open(snacks, host)
  return snacks.picker.pick({
    source = 'agents_toolkit',
    title = 'Agents',
    finder = function()
      return M.items(host.terminals(), host.visible)
    end,
    format = function(item)
      return M.format(item)
    end,
    layout = { preset = 'select' },
    confirm = function(picker, item)
      picker:close()
      if item ~= nil then
        host.focus(item.terminal)
      end
    end,
    actions = {
      agents_toolkit_stop = function(picker, item)
        if item == nil then
          return
        end
        host.close(item.terminal)
        if #host.terminals() == 0 then
          picker:close()
        else
          picker:refresh()
        end
      end,
    },
    win = {
      input = { keys = { [M.STOP_KEY] = { 'agents_toolkit_stop', mode = { 'n', 'i' }, desc = 'Stop the agent' } } },
      list = { keys = { [M.STOP_KEY] = { 'agents_toolkit_stop', desc = 'Stop the agent' } } },
    },
  })
end

return M
