-- The terminal host (host/terminal.lua) on a fake Snacks (tests/fake_snacks.lua): real windows and buffers, no process.
local t = require('harness')
local fake_snacks = require('fake_snacks')
local fakes = require('fakes')
local paths = require('agents_toolkit.core.paths')
local placement = require('agents_toolkit.core.placement')
local terminal = require('agents_toolkit.host.terminal')

local os = paths.current_os()
local base, snacks, host, closed, group, roots, stopped

local LAUNCHES = { '0123456789abcdef0123456789abcdef', 'fedcba9876543210fedcba9876543210' }
local CLI = { '/opt/tray/agents-toolkit-cli', 'run', '--launch', LAUNCHES[1] }

local function folder(name)
  local path = paths.full(base .. '/' .. name, os)
  vim.fn.mkdir(path, 'p')
  return path
end

local function reset()
  vim.cmd('silent! tabfirst')
  vim.cmd('silent! tabonly!')
  vim.cmd('silent! only!')
  vim.cmd('enew!')
  vim.cmd('cd ' .. vim.fn.fnameescape(base))
end

local function open(index, in_folder, title)
  return host.open({ launch = LAUNCHES[index], folder = in_folder or base, title = title or 'Claude', command = CLI })
end

local function window_of(agent)
  return vim.fn.win_findbuf(agent.buf)[1]
end

t.describe('snacks terminals', function()
  t.before_each(function()
    base = base or paths.full(vim.fn.tempname(), os)
    vim.fn.mkdir(base, 'p')
    base = vim.uv.fs_realpath(base) or base -- macOS's temporary folder is behind a link (/var -> /private/var)
    reset()
    snacks, closed, roots, stopped = fake_snacks.new(), {}, {}, {}
    group = vim.api.nvim_create_augroup('agents_toolkit_snacks_test', { clear = true })
    host = terminal.new({
      os = os,
      logger = fakes.logger(),
      augroup = group,
      placement = function() return placement.normalize({}) end,
      snacks = function() return snacks end,
      root = function(buf) return roots[buf] end,
      job_of = snacks.job_of,
      stop_job = function(job) stopped[#stopped + 1] = job end,
    })
    host.on_closed(function(agent) closed[#closed + 1] = agent.launch end)
  end)
  t.after_each(function()
    host.close_all()
    for _, panel in ipairs(snacks.terminal.list()) do
      panel:close()
    end
    vim.api.nvim_del_augroup_by_id(group)
    reset()
  end)

  t.it('opens the agent as a Snacks terminal at the bottom, 0.4 high, numbered after the shell', function()
    local agent = open(1)
    local opened = snacks.opened[1]
    t.eq(opened.cmd, CLI)
    t.eq(opened.opts.cwd, base)
    t.eq(opened.opts.count, 2, 'number 1 is the shell of <C-/>')
    t.eq(opened.opts.interactive, true)
    t.eq(opened.opts.auto_close, false)
    t.eq(opened.opts.start_insert, true, 'from Normal mode')
    t.eq(opened.opts.win, { position = 'bottom', height = 0.4, stack = true })
    t.eq(vim.api.nvim_buf_get_name(agent.buf), 'agents-toolkit://Claude')
    t.eq(vim.b[agent.buf].term_title, 'Claude', 'Snacks\' winbar shows the title')
    t.eq(vim.b[agent.buf].agents_toolkit_launch, LAUNCHES[1])
    t.eq(vim.api.nvim_get_current_win(), window_of(agent))
    t.eq(#vim.api.nvim_list_tabpages(), 1, 'no tab page of its own')
    t.eq(host.terminals(), { agent })
  end)

  t.it('numbers a second agent past every Snacks terminal, beside the first', function()
    snacks.terminal.open(nil, { count = 1 }) -- the <C-/> shell
    local first = open(1)
    local second = open(2, nil, 'Codex')
    t.eq(snacks.opened[2].opts.count, 2)
    t.eq(snacks.opened[3].opts.count, 3)
    local a, b = window_of(first), window_of(second)
    t.eq(vim.api.nvim_win_get_position(a)[1], vim.api.nvim_win_get_position(b)[1], 'one panel row')
    t.eq(host.terminals(), { first, second })
  end)

  t.it('takes Snacks\' position and size from setup()', function()
    t.eq(placement.snacks_window({ position = 'right', size = 60 }), { position = 'right', width = 60, stack = true })
    t.eq(placement.snacks_window({ position = 'float', size = 0.8 }),
      { position = 'float', width = 0.8, height = 0.8, stack = true })
  end)

  t.it('opens in the tab page whose folder or project root is the launch\'s', function()
    local project, other = folder('project'), folder('other')
    vim.cmd('tabnew')
    local tab_project = vim.api.nvim_get_current_tabpage()
    roots[vim.api.nvim_get_current_buf()] = project -- LazyVim.root() of that tab page's window
    vim.cmd('tabnew | tcd ' .. vim.fn.fnameescape(other))
    open(1, project)
    t.eq(snacks.opened[1].tab, tab_project)
    t.eq(vim.api.nvim_get_current_tabpage(), tab_project)
  end)

  t.it('raises and leaves nothing behind when the command does not start', function()
    snacks.fail_next = true
    local buffers = #vim.api.nvim_list_bufs()
    t.raises(function() open(1) end, 'is not executable')
    t.eq(#vim.api.nvim_list_bufs(), buffers)
    t.eq(host.terminals(), {})
  end)

  t.it('raises when Snacks is not there', function()
    local present = snacks
    snacks = nil
    local ok, err = pcall(open, 1)
    snacks = present
    t.falsy(ok)
    t.contains(err, 'Snacks')
  end)

  t.it('goes to a shown agent, and shows a hidden one again in its folder\'s tab page', function()
    local agent = open(1)
    vim.cmd('wincmd t')
    t.truthy(host.focus(agent))
    t.eq(vim.api.nvim_get_current_win(), window_of(agent))
    agent.panel:hide()
    t.falsy(host.visible(agent))
    local tab_base = vim.api.nvim_get_current_tabpage()
    roots[vim.api.nvim_get_current_buf()] = base -- the project root of the first tab page's window
    vim.cmd('tabnew | tcd ' .. vim.fn.fnameescape(folder('elsewhere')))
    t.truthy(host.focus(agent))
    t.truthy(host.visible(agent))
    t.eq(vim.api.nvim_win_get_tabpage(window_of(agent)), tab_base, 'back in its folder\'s tab page')
    t.eq(vim.api.nvim_get_current_win(), window_of(agent))
  end)

  t.it('closes the Snacks terminal and reports it when the process ends, leaving the shell', function()
    local shell = snacks.terminal.open(nil, { count = 1 })
    local agent = open(1)
    vim.api.nvim_exec_autocmds('TermClose', { buffer = agent.buf, group = group }) -- the plugin's handler only
    t.wait_for(function() return not vim.api.nvim_buf_is_valid(agent.buf) end, 2000, 'the agent\'s buffer to go')
    t.eq(closed, { LAUNCHES[1] })
    t.truthy(shell:valid(), 'the shell terminal stays')
    t.eq(host.terminals(), {})
  end)

  t.it('closes the Snacks terminal on close (the wipe ends a real job; no jobstop before it)', function()
    local agent = open(1)
    host.close(agent)
    t.falsy(vim.api.nvim_buf_is_valid(agent.buf))
    t.contains(snacks.calls[#snacks.calls], 'close')
    t.eq(stopped, {}, 'a made-up job does not run')
    t.eq(closed, { LAUNCHES[1] })
  end)

  t.it('reports an agent whose buffer the user deleted', function()
    local agent = open(1)
    vim.api.nvim_buf_delete(agent.buf, { force = true })
    t.eq(closed, { LAUNCHES[1] })
  end)

  t.it('toggles: hides the agents of this tab page, then shows the hidden ones', function()
    t.eq(host.toggle(), 'none')
    local first, second = open(1), open(2)
    t.eq(host.toggle(), 'hidden')
    t.falsy(host.visible(first) or host.visible(second))
    t.eq(host.toggle(), 'shown')
    t.truthy(host.visible(first) and host.visible(second))
    t.eq(vim.api.nvim_get_current_win(), window_of(second))
  end)

  t.it('gives the agent\'s window a Snacks terminal\'s look and winbar, also when shown again', function()
    local editor = vim.api.nvim_get_current_win()
    for name, value in pairs({ number = true, relativenumber = true, cursorline = true, signcolumn = 'yes' }) do
      vim.wo[editor][name] = value -- the user's options, which a new window takes over
    end
    local function looks_right(win, label)
      for name, value in pairs(terminal.WINDOW_OPTIONS) do
        t.eq(vim.wo[win][name], value, label .. ': ' .. name)
      end
      t.eq(vim.wo[win].winbar, "2: %{get(b:, 'term_title', '')}", label .. ': winbar')
    end
    local agent = open(1)
    looks_right(window_of(agent), 'opened')
    agent.panel:hide()
    vim.api.nvim_set_current_win(editor)
    host.focus(agent)
    looks_right(window_of(agent), 'shown again')
    vim.cmd('topleft sbuffer ' .. agent.buf) -- the user shows it in a window of their own
    looks_right(vim.api.nvim_get_current_win(), 'another window')
    for name, value in pairs({ number = false, relativenumber = false, cursorline = false, signcolumn = 'auto' }) do
      vim.wo[editor][name] = value
    end
  end)

  t.it('knows when Neovim can take a window: not while a prompt or the command-line is up', function()
    t.truthy(terminal.ready({ mode = 'n', blocking = false }, ''))
    t.truthy(terminal.ready({ mode = 'i', blocking = false }, ''))
    t.truthy(terminal.ready({ mode = 't', blocking = false }, ''))
    t.falsy(terminal.ready({ mode = 'r', blocking = true }, ''), 'Press ENTER')
    t.falsy(terminal.ready({ mode = 'rm', blocking = true }, ''), '-- More --')
    t.falsy(terminal.ready({ mode = 'r?', blocking = true }, ''), 'a confirmation')
    t.falsy(terminal.ready({ mode = 'c', blocking = false }, ''), 'the command-line')
    t.falsy(terminal.ready({ mode = 'n', blocking = false }, ':'), 'the command-line window')
    t.falsy(terminal.ready({ mode = 'no', blocking = true }, ''), 'half a command')
    t.truthy(host.ready())
  end)

  t.it('counts agents from 2 and keeps the rules of buffer names and unsaved buffers', function()
    t.eq(terminal.next_number({}), 2)
    t.eq(terminal.next_number({ 1 }), 2)
    t.eq(terminal.next_number({ 1, 4, 'x' }), 5)
  end)
end)
