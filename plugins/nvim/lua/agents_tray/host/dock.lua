-- The windows of agent terminals: a dock at the bottom (or right) of the folder's tab page, like an IDE's terminal
-- panel, or a tab page of its own (core/placement.lua has the rules). Ex commands (:botright {N}new, :rightbelow
-- vertical new) rather than nvim_open_win splits, which Neovim 0.10 does not fully have.
local paths = require('agents_tray.core.paths')
local placement = require('agents_tray.core.placement')

local M = {}

--- The window variable that marks a dock window (its value: the position).
M.MARK = 'agents_tray_dock'

local function is_float(win)
  return vim.api.nvim_win_get_config(win).relative ~= ''
end

--- Whether a window is the last one (floating windows aside) of its tab page.
local function is_last(win)
  if is_float(win) then
    return false
  end
  local others = vim.tbl_filter(function(other)
    return other ~= win and not is_float(other)
  end, vim.api.nvim_tabpage_list_wins(vim.api.nvim_win_get_tabpage(win)))
  return #others == 0
end

local function change_folder(command, folder)
  vim.api.nvim_cmd({ cmd = command, args = { folder }, magic = { file = false } }, {})
end

local function set_local(win, option, value)
  vim.api.nvim_set_option_value(option, value, { win = win, scope = 'local' })
end

--- The tab page the launch's folder belongs to (placement.choose_tab).
function M.target_tab(folder, os)
  local tabs = vim.tbl_map(function(tab)
    local number = vim.api.nvim_tabpage_get_number(tab)
    return { id = tab, cwd = vim.fn.getcwd(-1, number), has_local = vim.fn.haslocaldir(-1, number) == 1 }
  end, vim.api.nvim_list_tabpages())
  return placement.choose_tab(tabs, vim.api.nvim_get_current_tabpage(), function(cwd)
    return paths.same(cwd, folder, os)
  end)
end

--- The dock windows of a tab page: marked windows that show an agent's buffer (`is_agent(buf)`).
function M.dock_windows(tab, is_agent)
  return vim.tbl_filter(function(win)
    return vim.w[win][M.MARK] ~= nil and is_agent(vim.api.nvim_win_get_buf(win))
  end, vim.api.nvim_tabpage_list_wins(tab))
end

--- The dock window a new agent goes beside: the rightmost one at the bottom, the lowest one at the right.
local function last_dock(docks, position)
  local axis = position == 'right' and 1 or 2
  local best = docks[1]
  for _, win in ipairs(docks) do
    if vim.api.nvim_win_get_position(win)[axis] > vim.api.nvim_win_get_position(best)[axis] then
      best = win
    end
  end
  return best
end

local function editor()
  return { lines = vim.o.lines, columns = vim.o.columns, cmdheight = vim.o.cmdheight }
end

--- Splits a dock window (or makes the dock) in the current tab page; `verb` is 'new' (a new empty buffer) or 'split'.
local function split_dock(place, docks, verb)
  if #docks > 0 then
    vim.api.nvim_set_current_win(last_dock(docks, place.position))
    vim.cmd((place.position == 'right' and 'rightbelow ' or 'rightbelow vertical ') .. verb)
  else
    local length = placement.dock_length(place, editor())
    vim.cmd(string.format('botright %s%d%s', place.position == 'right' and 'vertical ' or '', length, verb))
  end
  return vim.api.nvim_get_current_win()
end

--- Opens a window for an agent and makes it current. Without `buf` it shows a new empty buffer (for the job to start
--- in); with `buf` it shows that buffer (an agent shown again). 'tab': a new tab page, :tcd to the folder; a dock:
--- a split in the folder's tab page, beside the dock windows there, :lcd to the folder when the tab page has another.
function M.open_window(place, folder, os, buf, is_agent)
  if place.position == 'tab' then
    vim.cmd(buf and string.format('$tab sbuffer %d', buf) or '$tabnew')
    change_folder('tcd', folder)
    return vim.api.nvim_get_current_win()
  end
  local tab = M.target_tab(folder, os)
  vim.api.nvim_set_current_tabpage(tab)
  local win = split_dock(place, M.dock_windows(tab, is_agent), buf and 'split' or 'new')
  if buf then
    vim.api.nvim_win_set_buf(win, buf)
  end
  vim.w[win][M.MARK] = place.position
  set_local(win, place.position == 'right' and 'winfixwidth' or 'winfixheight', true)
  if not paths.same(vim.fn.getcwd(0), folder, os) then
    change_folder('lcd', folder)
  end
  return win
end

--- Closes a window opened for an agent whose start failed (a tab page's last window shows an empty buffer instead).
function M.discard(win, place)
  if not vim.api.nvim_win_is_valid(win) then
    return
  end
  if place.position == 'tab' and #vim.api.nvim_list_tabpages() > 1 then
    pcall(vim.cmd, vim.api.nvim_tabpage_get_number(vim.api.nvim_win_get_tabpage(win)) .. 'tabclose!')
  else
    M.close_window(win)
  end
end

--- Closes one window, but never a tab page's last one: that one shows a new empty buffer and is a dock no more.
function M.close_window(win)
  if not is_last(win) then
    pcall(vim.api.nvim_win_close, win, true)
    return
  end
  vim.api.nvim_win_set_buf(win, vim.api.nvim_create_buf(true, false))
  vim.w[win][M.MARK] = nil
  set_local(win, 'winfixheight', false)
  set_local(win, 'winfixwidth', false)
end

--- Before `buf` is wiped (which closes its windows): a window of it that is its tab page's last one gets a new
--- empty buffer instead, so the wipe keeps that tab page.
function M.keep_last_windows(buf)
  for _, win in ipairs(vim.fn.win_findbuf(buf)) do
    if vim.api.nvim_win_is_valid(win) and is_last(win) then
      M.close_window(win)
    end
  end
end

return M
