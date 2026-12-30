-- The agents' terminals: Snacks terminals (Snacks.terminal.open), so an agent opens in the panel LazyVim's <C-/>
-- terminal uses, beside the terminals already there, with Snacks' winbar ("N: title"), in the tab page of its folder
-- (host/tabs.lua). The buffer is renamed `agents-toolkit://<title>` (host/session.lua says why). Hiding the window (q, or
-- the toggle) keeps the agent running; ide.focus shows it again. When the process ends, or Agents Toolkit closes it, the
-- Snacks terminal closes (window and buffer) and the helper is told; also when the user deletes the buffer.
local constants = require('agents_toolkit.core.constants')
local placement = require('agents_toolkit.core.placement')
local tabs = require('agents_toolkit.host.tabs')

local M = {}

--- Buffer types :qa does not ask about (Neovim's bt_dontwrite).
local NOT_WRITTEN = { nofile = true, nowrite = true, terminal = true, prompt = true }

--- Snacks terminal number 1 is the shell of LazyVim's <C-/>: agents count from 2.
local FIRST_AGENT_NUMBER = 2

--- The window options of a Snacks terminal (its "minimal" style), set on an agent's window whenever it is shown: a
--- window that took the user's options (line numbers, a cursor line, ...) would show them in the panel.
M.WINDOW_OPTIONS = {
  number = false,
  relativenumber = false,
  signcolumn = 'no',
  foldcolumn = '0',
  statuscolumn = '',
  spell = false,
  list = false,
  cursorline = false,
  cursorcolumn = false,
  colorcolumn = '',
}

--- Snacks' winbar of terminal `number`: "2: <title>" (b:term_title, which the agent may set).
function M.winbar(number)
  return string.format("%d: %%{get(b:, 'term_title', '')}", number)
end

--- Whether Neovim can take a new window now: not while it shows a prompt ("Press ENTER", "-- More --", a
--- confirmation; modes r, rm, r?), is in the command-line or its window, or waits for the rest of a command.
function M.ready(mode, cmdwin)
  return not mode.blocking and not mode.mode:match('^r') and mode.mode ~= 'c' and cmdwin == ''
end

--- The buffer name for a title: `agents-toolkit://<title>`, with ` (2)`, ` (3)`, ... when `exists(name)` says it is taken.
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

--- Whether to enter Terminal mode when an agent opens: only when the user was in Normal or Terminal mode, so typing,
--- a selection or a command line in another buffer is never switched to another mode.
function M.enters_terminal_mode(mode)
  return mode == 'n' or mode == 'nt' or mode == 't'
end

--- The Snacks number for a new agent: past every Snacks terminal's (b:snacks_terminal.id), at least 2.
function M.next_number(numbers)
  local highest = FIRST_AGENT_NUMBER - 1
  for _, number in ipairs(numbers) do
    if type(number) == 'number' and number > highest then
      highest = number
    end
  end
  return highest + 1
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

--- The terminal job of a buffer (its channel), or nil when the buffer is no running terminal.
local function terminal_job(buf)
  if not vim.api.nvim_buf_is_valid(buf) or vim.bo[buf].buftype ~= 'terminal' then
    return nil
  end
  local channel = vim.bo[buf].channel
  return channel > 0 and channel or nil
end

--- Gives the windows showing an agent the look of a Snacks terminal, and its winbar when Snacks set none.
local function dress(terminal)
  for _, win in ipairs(vim.fn.win_findbuf(terminal.buf)) do
    for name, value in pairs(M.WINDOW_OPTIONS) do
      pcall(vim.api.nvim_set_option_value, name, value, { win = win, scope = 'local' })
    end
    if vim.wo[win].winbar == '' then
      pcall(vim.api.nvim_set_option_value, 'winbar', M.winbar(terminal.number), { win = win, scope = 'local' })
    end
  end
end

--- Whether a job still runs.
local function running(job)
  return job ~= nil and vim.fn.jobwait({ job }, 0)[1] == -1
end

--- The Snacks terminals there are now (a set of their objects).
local function panels(snacks)
  local ok, list = pcall(function()
    return snacks.terminal.list()
  end)
  local set = {}
  for _, panel in ipairs(ok and list or {}) do
    set[panel] = true
  end
  return set
end

--- Closes the Snacks terminals an open that failed left (also when Snacks.terminal.open raised before returning one).
local function discard_new_panels(snacks, before, panel)
  local leftovers = panel and { [panel] = true } or {}
  for known in pairs(panels(snacks)) do
    if not before[known] then
      leftovers[known] = true
    end
  end
  for leftover in pairs(leftovers) do
    pcall(function()
      leftover:close()
    end)
  end
end

--- options = {
---   os, logger, augroup,
---   placement(): { position, size } (core/placement.lua), read at each open,
---   snacks(): the Snacks module (host/lazyvim.lua), root(buf): a buffer's project root,
---   job_of(buf), stop_job(job): the terminal job of a buffer and jobstop, unless a test gives others,
--- }. Returns the host the helper drives (see core/ide/helper.lua), with toggle() and terminals() besides.
function M.new(options)
  local logger, augroup = options.logger, options.augroup
  local job_of = options.job_of or terminal_job
  local stop_job = options.stop_job or vim.fn.jobstop
  local open_terminals = {} -- launch id -> terminal, while it runs
  local order = {} -- launch ids, oldest first
  local finished = {} -- terminal -> true
  local listeners = {}

  local function numbers()
    local snacks = options.snacks()
    local ok, list = pcall(function()
      return snacks.terminal.list()
    end)
    return vim.tbl_map(function(panel)
      local info = vim.b[panel.buf].snacks_terminal
      return type(info) == 'table' and info.id or nil
    end, ok and list or {})
  end

  --- The Snacks terminal closes (its window, and its buffer, whose wipe ends the job).
  local function remove(terminal)
    pcall(function()
      terminal.panel:close()
    end)
    if vim.api.nvim_buf_is_valid(terminal.buf) then
      pcall(vim.api.nvim_buf_delete, terminal.buf, { force = true })
    end
  end

  local function finish(terminal, why, later)
    if finished[terminal] then
      return
    end
    finished = vim.tbl_extend('force', finished, { [terminal] = true })
    open_terminals = without(open_terminals, terminal.launch)
    order = vim.tbl_filter(function(id)
      return id ~= terminal.launch
    end, order)
    logger.info(string.format('The terminal of launch %s closed: %s.', terminal.launch, why))
    if later then
      vim.schedule(function()
        remove(terminal)
      end)
    else
      remove(terminal)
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
      desc = 'Agents Toolkit: report a closed agent terminal',
      callback = function()
        finish(terminal, 'its buffer was closed', true)
      end,
    })
    vim.api.nvim_create_autocmd('BufWinEnter', {
      group = augroup,
      buffer = terminal.buf,
      desc = 'Agents Toolkit: an agent\'s window looks like a Snacks terminal',
      callback = function()
        dress(terminal)
      end,
    })
    vim.api.nvim_create_autocmd('TermClose', {
      group = augroup,
      buffer = terminal.buf,
      once = true,
      desc = 'Agents Toolkit: close an agent terminal whose process ended',
      callback = function()
        local status = type(vim.v.event) == 'table' and vim.v.event.status or nil
        finish(terminal, 'its process ended with code ' .. tostring(status), true)
      end,
    })
  end

  local function go_to_tab(folder)
    vim.api.nvim_set_current_tabpage(tabs.target(folder, options.os, options.root))
  end

  local host = {}

  --- False while Neovim shows a prompt or the command-line: the helper's ide.open waits (see M.ready).
  function host.ready()
    return M.ready(vim.api.nvim_get_mode(), vim.fn.getcmdwintype())
  end

  --- Opens the launch's Snacks terminal in its folder's tab page and focuses it; raises (leaving nothing behind)
  --- when Snacks or the command cannot.
  function host.open(open)
    local mode = vim.api.nvim_get_mode().mode
    local snacks = options.snacks()
    if snacks == nil then
      error('Snacks (snacks.nvim) is not available.', 0)
    end
    go_to_tab(open.folder)
    local before = panels(snacks)
    local number = M.next_number(numbers())
    local ok, panel = pcall(snacks.terminal.open, vim.list_slice(open.command, 1), {
      cwd = open.folder,
      count = number,
      interactive = true,
      auto_close = false, -- the plugin closes it on any exit (Snacks keeps it on an error exit) and reports it
      start_insert = M.enters_terminal_mode(mode),
      win = placement.snacks_window(options.placement()),
    })
    local buf = ok and type(panel) == 'table' and panel.buf or nil
    local job = buf and job_of(buf)
    if job == nil then
      discard_new_panels(snacks, before, ok and panel or nil)
      error(open.command[1] .. ' is not executable' .. (ok and '.' or (' (' .. tostring(panel) .. ').')), 0)
    end
    rename(buf, M.buffer_name(open.title, name_exists))
    vim.b[buf].agents_toolkit_launch = open.launch
    vim.b[buf].term_title = open.title -- Snacks' winbar shows it until the agent sets a title of its own
    local terminal = {
      launch = open.launch, buf = buf, job = job, folder = open.folder, title = open.title, panel = panel, number = number,
    }
    watch(terminal)
    dress(terminal)
    open_terminals = vim.tbl_extend('force', open_terminals, { [open.launch] = terminal })
    order = vim.list_extend(vim.list_slice(order, 1), { open.launch })
    return terminal
  end

  --- Whether an agent's terminal shows in a window.
  function host.visible(terminal)
    return vim.api.nvim_buf_is_valid(terminal.buf) and window_of(terminal.buf) ~= nil
  end

  --- Goes to the agent's window; when it is hidden, shows it again (in its folder's tab page) and focuses it. Snacks
  --- enters Terminal mode on entering an agent's terminal, as with its other terminals. False when the agent is gone.
  function host.focus(terminal)
    if finished[terminal] or not vim.api.nvim_buf_is_valid(terminal.buf) then
      return false
    end
    local win = window_of(terminal.buf)
    if win ~= nil then
      vim.api.nvim_set_current_win(win)
      return true
    end
    go_to_tab(terminal.folder)
    terminal.panel:show()
    dress(terminal)
    terminal.panel:focus()
    return true
  end

  --- Closes the agent: its Snacks terminal, whose buffer wipe ends the job. No jobstop before the wipe: on Neovim
  --- 0.12 (Windows) a jobstop, then the wipe of a terminal next to a window that just closed, crashes Neovim.
  function host.close(terminal)
    finish(terminal, 'Agents Toolkit closed it', false)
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

  --- Hides the agents shown in the current tab page, or, when none is shown there, shows every hidden agent and
  --- focuses the last. Returns 'hidden', 'shown' or 'none' (no agents).
  function host.toggle()
    local agents = host.terminals()
    if #agents == 0 then
      return 'none'
    end
    local tab = vim.api.nvim_get_current_tabpage()
    local shown_here = vim.tbl_filter(function(terminal)
      local win = window_of(terminal.buf)
      return win ~= nil and vim.api.nvim_win_get_tabpage(win) == tab
    end, agents)
    if #shown_here > 0 then
      for _, terminal in ipairs(shown_here) do
        terminal.panel:hide()
      end
      return 'hidden'
    end
    for _, terminal in ipairs(agents) do
      if window_of(terminal.buf) == nil then
        terminal.panel:show()
        dress(terminal)
      end
    end
    host.focus(agents[#agents])
    return 'shown'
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

  --- The running agent terminals, oldest first.
  function host.terminals()
    return vim.tbl_map(function(id)
      return open_terminals[id]
    end, order)
  end

  return host
end

return M
