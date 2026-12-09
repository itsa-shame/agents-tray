-- The agents' terminals in Neovim: the tray's CLI as a terminal job in a window of the launch's folder (a dock at the
-- bottom of its tab page by default, host/dock.lua), the buffer named `agents-tray://<title>`. The buffer is unlisted
-- and hidden rather than unloaded when its window closes (the agent keeps running; ide.focus shows it again). When the
-- process ends, or the Agents Tray closes it, its windows close (a tab page's last window shows an empty buffer
-- instead; with the 'tab' position the tab page closes), the buffer is wiped (no "[Process exited]" stays) and the
-- helper is told; also when the user deletes the buffer.
local constants = require('agents_tray.core.constants')
local dock = require('agents_tray.host.dock')

local M = {}

--- Buffer types :qa does not ask about (Neovim's bt_dontwrite).
local NOT_WRITTEN = { nofile = true, nowrite = true, terminal = true, prompt = true }

--- Whether this Neovim starts terminal jobs with jobstart({term = true}) (0.11 and newer) or termopen() (0.10).
function M.uses_jobstart_term(has)
  return has('nvim-0.11') == 1
end

--- Starts `command` (a list: run directly, no shell) as a terminal job in the current buffer.
function M.start_job(command, cwd, on_exit, has)
  if M.uses_jobstart_term(has or vim.fn.has) then
    return vim.fn.jobstart(command, { term = true, cwd = cwd, on_exit = on_exit })
  end
  return vim.fn.termopen(command, { cwd = cwd, on_exit = on_exit })
end

--- The buffer name for a title: `agents-tray://<title>`, with ` (2)`, ` (3)`, ... when `exists(name)` says it is taken.
function M.buffer_name(title, exists)
  local base = constants.BUFFER_SCHEME .. (title:gsub('%c', ' '))
  if not exists(base) then
    return base
  end
  local number = 2
  while exists(string.format('%s (%d)', base, number)) do
    number = number + 1
  end
  return string.format('%s (%d)', base, number)
end

--- The names of the buffers :qa would ask about, from getbufinfo({bufmodified = 1}).
function M.unsaved_names(infos, buftype_of)
  local names = {}
  for _, info in ipairs(infos) do
    if not NOT_WRITTEN[buftype_of(info.bufnr)] then
      names[#names + 1] = info.name ~= '' and vim.fn.fnamemodify(info.name, ':~:.') or '[No Name]'
    end
  end
  return names
end

--- Whether to enter Terminal mode after showing an agent: only when the user was in Normal or Terminal mode, so the
--- agent is ready for typing (as a VS Code terminal takes the focus) but typing, a selection or a command line in
--- another buffer is never switched to another mode.
function M.enters_terminal_mode(mode)
  return mode == 'n' or mode == 'nt' or mode == 't'
end

local function name_exists(name)
  for _, buf in ipairs(vim.api.nvim_list_bufs()) do
    if vim.api.nvim_buf_get_name(buf) == name then
      return true
    end
  end
  return false
end

--- Renames the terminal buffer. Neovim keeps the old `term://...` name as an unlisted alternate buffer, and loading
--- that one (`<C-^>`, a session's `balt`) would run the command again: it is wiped.
local function rename(buf, name)
  local old = vim.api.nvim_buf_get_name(buf)
  vim.api.nvim_buf_set_name(buf, name)
  if old == '' then
    return
  end
  for _, other in ipairs(vim.api.nvim_list_bufs()) do
    if other ~= buf and not vim.api.nvim_buf_is_loaded(other) and vim.api.nvim_buf_get_name(other) == old then
      pcall(vim.api.nvim_buf_delete, other, { force = true })
    end
  end
end

local function without(map, key)
  local copy = {}
  for known, value in pairs(map) do
    if known ~= key then
      copy[known] = value
    end
  end
  return copy
end

--- A window showing `buf`, one in the current tab page first.
local function window_of(buf)
  local current_tab = vim.api.nvim_get_current_tabpage()
  local windows = vim.fn.win_findbuf(buf)
  for _, win in ipairs(windows) do
    if vim.api.nvim_win_get_tabpage(win) == current_tab then
      return win
    end
  end
  return windows[1]
end

--- Whether a job still runs.
local function running(job)
  return job ~= nil and vim.fn.jobwait({ job }, 0)[1] == -1
end

local function enter_terminal_mode(mode, buf)
  if M.enters_terminal_mode(mode) and vim.bo[buf].buftype == 'terminal' then
    vim.cmd('startinsert')
  end
end

--- options = {
---   os, logger, augroup,
---   placement(): { position, size } (core/placement.lua), read at each open,
---   start_job(command, cwd, on_exit) -> job id, stop_job(job): M.start_job and jobstop unless a test gives others,
--- }. Returns the host the helper drives (see core/ide/helper.lua).
function M.new(options)
  local logger, augroup = options.logger, options.augroup
  local start_job = options.start_job or M.start_job
  local stop_job = options.stop_job or vim.fn.jobstop
  local open_terminals = {} -- launch id -> terminal, while it runs
  local finished = {} -- terminal -> true
  local listeners = {}

  local function is_agent(buf)
    for _, terminal in pairs(open_terminals) do
      if terminal.buf == buf then
        return true
      end
    end
    return false
  end

  --- The wipe closes its windows; in a dock, a tab page's last window shows an empty buffer instead (with the 'tab'
  --- position the tab page closes).
  local function remove_buffer(terminal)
    if not vim.api.nvim_buf_is_valid(terminal.buf) then
      return
    end
    if terminal.position ~= 'tab' then
      dock.keep_last_windows(terminal.buf)
    end
    pcall(vim.api.nvim_buf_delete, terminal.buf, { force = true })
  end

  local function finish(terminal, why, later)
    if finished[terminal] then
      return
    end
    finished = vim.tbl_extend('force', finished, { [terminal] = true })
    open_terminals = without(open_terminals, terminal.launch)
    logger.info(string.format('The terminal of launch %s closed: %s.', terminal.launch, why))
    if later then
      vim.schedule(function()
        remove_buffer(terminal)
      end)
    else
      remove_buffer(terminal)
    end
    for _, listener in ipairs(vim.list_slice(listeners, 1)) do
      listener(terminal)
    end
  end

  local function watch(terminal)
    vim.api.nvim_create_autocmd({ 'BufUnload', 'BufWipeout' }, {
      group = augroup,
      buffer = terminal.buf,
      once = true,
      desc = 'Agents Tray: report a closed agent terminal',
      callback = function()
        finish(terminal, 'its buffer was closed', true)
      end,
    })
  end

  --- Starts the launch in the current (new, empty) buffer; returns the terminal.
  local function start_here(open, buf, position, started)
    local terminal
    local job = start_job(open.command, open.folder, function(_, code)
      if terminal ~= nil then
        finish(terminal, string.format('its process ended with code %d', code), true)
      end
    end)
    if job == 0 then
      error('Neovim refused the command (invalid arguments).', 0)
    elseif job == -1 then
      error(open.command[1] .. ' is not executable.', 0)
    end
    started(job)
    vim.bo[buf].buflisted = false
    vim.bo[buf].bufhidden = 'hide'
    rename(buf, M.buffer_name(open.title, name_exists))
    vim.b[buf].agents_tray_launch = open.launch
    terminal = { launch = open.launch, buf = buf, job = job, folder = open.folder, title = open.title, position = position }
    watch(terminal)
    return terminal
  end

  local host = {}

  --- Opens the launch's terminal where the placement says and shows it; raises (leaving nothing behind) when Neovim
  --- cannot.
  function host.open(open)
    local mode = vim.api.nvim_get_mode().mode
    local place = options.placement()
    local win = dock.open_window(place, open.folder, options.os, nil, is_agent)
    local buf = vim.api.nvim_win_get_buf(win)
    local job = nil
    local ok, result = pcall(start_here, open, buf, place.position, function(started)
      job = started
    end)
    if not ok then
      dock.discard(win, place)
      pcall(vim.api.nvim_buf_delete, buf, { force = true })
      if running(job) then
        pcall(stop_job, job)
      end
      error(result, 0)
    end
    open_terminals = vim.tbl_extend('force', open_terminals, { [open.launch] = result })
    enter_terminal_mode(mode, buf)
    return result
  end

  --- Goes to the agent's window; when none shows it any more (its window was closed, the agent kept running), opens
  --- one where the placement says (the dock of its folder's tab page). False when the agent is gone.
  function host.focus(terminal)
    if finished[terminal] or not vim.api.nvim_buf_is_valid(terminal.buf) then
      return false
    end
    local mode = vim.api.nvim_get_mode().mode
    local win = window_of(terminal.buf)
    if win ~= nil then
      vim.api.nvim_set_current_win(win)
    else
      dock.open_window(options.placement(), terminal.folder, options.os, terminal.buf, is_agent)
    end
    enter_terminal_mode(mode, terminal.buf)
    return true
  end

  --- Closes the agent: its windows, then its buffer, whose wipe ends the job. No jobstop before the wipe: on Neovim
  --- 0.12 (Windows) a jobstop, then the wipe of a terminal next to a window that just closed, crashes Neovim.
  function host.close(terminal)
    finish(terminal, 'Agents Tray closed it', false)
    if running(terminal.job) then
      pcall(stop_job, terminal.job)
    end
  end

  --- Closes every agent terminal (Neovim is exiting, or the plugin stops).
  function host.close_all()
    for _, terminal in pairs(open_terminals) do
      host.close(terminal)
    end
  end

  function host.on_closed(listener)
    listeners = vim.list_extend(vim.list_slice(listeners, 1), { listener })
    return function()
      listeners = vim.tbl_filter(function(known)
        return known ~= listener
      end, listeners)
    end
  end

  function host.unsaved_buffers()
    return M.unsaved_names(vim.fn.getbufinfo({ bufmodified = 1 }), function(buf)
      return vim.bo[buf].buftype
    end)
  end

  --- The running agent terminals, for :checkhealth.
  function host.terminals()
    return vim.tbl_values(open_terminals)
  end

  return host
end

return M
