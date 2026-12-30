-- The plugin, installed as the tray installs it, in a Neovim with real snacks.nvim (from .tests/snacks.nvim) and a
-- fake LazyVim global, against a fake backend on the real channel: attach, ide.open into Snacks' bottom panel beside a
-- <C-/>-like shell terminal, ide.focus, ide.close, the notifications, project roots, a lost connection, sessions and
-- exit. The steps run in order and share one Neovim (a later step expects what an earlier one left).
local t = require('harness')
local support = require('support')

local LAUNCH = '0123456789abcdef0123456789abcdef'
local EXITING = '11111111222243338444555555555555'
local UNSAVED = 'aaaaaaaabbbbccccddddeeeeeeeeeeee'
local AT_EXIT = 'ffffffffeeeeddddccccbbbbbbbbbbbb'
local UNKNOWN = '99999999999999999999999999999999'
local SECOND = '22222222333344448555666666666666'
local PROMPTED = '33333333444455558666777777777777'

local ctx = { told = {}, quits = 0 }

local function need_snacks()
  if ctx.no_snacks then
    t.skip('no snacks.nvim in .tests/snacks.nvim (scripts/ci-linux.sh clones it)')
  end
end

local function agent_buffers()
  return vim.tbl_filter(function(buf)
    return vim.api.nvim_buf_get_name(buf):find('agents-toolkit://', 1, true) == 1
      and vim.api.nvim_buf_get_name(buf) ~= 'agents-toolkit://log'
  end, vim.api.nvim_list_bufs())
end

-- Terminals of agents: the plugin's own (agents-toolkit://) and any that runs the CLI, as one restored from a session
-- would. Not any name with "agents-toolkit" in it: a terminal's name holds its folder and command, and a checkout of this
-- repository puts that in the shell terminal's (the test Neovim it runs lies under it).
local function agent_terminals()
  return vim.tbl_filter(function(buf)
    local name = vim.api.nvim_buf_get_name(buf)
    return vim.bo[buf].buftype == 'terminal'
      and (name:find('agents-toolkit://', 1, true) == 1 or name:find('agents-toolkit-cli', 1, true) ~= nil)
  end, vim.api.nvim_list_bufs())
end

local function open(launch, command, title)
  return ctx.backend.ask('ide.open', { launch = launch, folder = ctx.workspace, title = title or 'Claude',
    command = command })
end

local function tab_windows()
  return vim.tbl_filter(function(win)
    return vim.api.nvim_win_get_config(win).relative == ''
  end, vim.api.nvim_tabpage_list_wins(0))
end

local function position(win)
  return vim.api.nvim_win_get_position(win)
end

local function wait_tab_closed(launch, from)
  return ctx.backend.wait(function(message)
    return message.method == 'ide.tabClosed' and message.params.launch == launch
  end, 10000, 'ide.tabClosed of ' .. launch, from)
end

--- A command that waits (a headless Neovim): the shell of the <C-/>-like terminal.
local function waiting_shell()
  return { vim.v.progpath, '--headless', '-u', 'NONE', '-n', '-i', 'NONE' }
end

t.describe('integration', function()
  t.it('installs as the tray does and loads from the pack folder (no UI: no autostart)', function()
    ctx.site, ctx.plugin = support.install(_G.AGENTS_TOOLKIT_PLUGIN_ROOT)
    ctx.data, ctx.workspace = support.data_folder(), support.temp_folder('workspace')
    ctx.cli = support.fake_cli(support.temp_folder('cli'))
    ctx.no_snacks = not support.lazyvim_here(_G.AGENTS_TOOLKIT_PLUGIN_ROOT)
    need_snacks()
    vim.o.showmode = false -- the picker's Insert mode would print "-- INSERT --" into the test output
    vim.cmd('cd ' .. vim.fn.fnameescape(ctx.workspace))
    vim.env.AGENTS_TOOLKIT_DATA = ctx.data
    vim.env.NVIM = nil -- run from another Neovim (tests/run.lua), this one would count as nested
    vim.o.packpath = ctx.site
    vim.cmd('packloadall!')
    t.eq(vim.g.loaded_agents_toolkit, true)
    t.eq(vim.fn.exists(':AgentsToolkitPick'), 2)
    t.eq(require('agents_toolkit.autostart').last_decision(), 'wait-ui')
    local source = debug.getinfo(require('agents_toolkit').start, 'S').source
    t.truthy(support.same_folder(vim.fn.fnamemodify(source:sub(2), ':h:h:h'), ctx.plugin), source)
    t.eq(require('agents_toolkit').status().state, 'not started')
  end)

  t.it('tries again quietly until the backend starts, then attaches', function()
    need_snacks()
    require('agents_toolkit').setup({
      quit = function() ctx.quits = ctx.quits + 1 end,
      notify = function(text) ctx.told[#ctx.told + 1] = text end,
    })
    require('agents_toolkit').start()
    vim.wait(300)
    t.eq(require('agents_toolkit').status().state, 'connecting')
    ctx.backend = support.backend(support.endpoint(ctx.data))
    local attach = ctx.backend.wait(function(m) return m.method == 'ide.attach' end, 5000, 'ide.attach')
    t.eq(attach.params.protocol, 1)
    t.eq(attach.params.app, 'neovim')
    t.eq(attach.params.pid, vim.fn.getpid())
    t.eq(attach.params.plugin, '2.1.0')
    t.eq(attach.params.ide, require('agents_toolkit').ide_version())
    t.eq(attach.params.launches, {})
    t.eq(#attach.params.folders, 1)
    t.truthy(support.same_folder(attach.params.folders[1], ctx.workspace), attach.params.folders[1])
    t.wait_for(function() return require('agents_toolkit').status().state == 'attached' end, 3000, 'attached')
    local outages = vim.tbl_filter(function(line) return line:find('No Agents Toolkit backend', 1, true) ~= nil end,
      require('agents_toolkit').logger().lines())
    t.eq(#outages, 1, 'the outage is logged once')
    t.truthy(require('agents_toolkit').status().keys, 'the <leader>aT keys are on')
  end)

  t.it('refuses or skips what it must not open, leaving nothing behind', function()
    need_snacks()
    local windows = #tab_windows()
    local elsewhere = ctx.backend.ask('ide.open', { launch = LAUNCH, folder = support.temp_folder('elsewhere'),
      title = 'x', command = ctx.cli.waiting(ctx.workspace, LAUNCH) })
    t.eq(elsewhere.result.reason, 'folderNotOpen')
    t.eq(open(LAUNCH, { vim.v.progpath, 'run' }).result.reason, 'refused')
    t.eq(open('not-a-launch', ctx.cli.waiting(ctx.workspace, LAUNCH)).result.reason, 'refused')
    local missing = support.join(ctx.workspace, 'missing', support.windows and 'agents-toolkit-cli.exe' or 'agents-toolkit-cli')
    local failed = open(LAUNCH, { missing, 'run' }).result
    t.eq(failed.reason, 'failed')
    t.contains(failed.message, 'not executable')
    t.wait_for(function() return #tab_windows() == windows end, 3000, 'the failed terminal to close')
    t.eq(#agent_buffers(), 0)
    t.eq(#ctx.told, 3, 'refused and failed opens are shown to the user')
  end)

  t.it('opens the agent in Snacks\' bottom panel, beside the <C-/> terminal', function()
    need_snacks()
    -- As LazyVim's <C-/> does (auto_close off: wiping it at the end would report its exit code as an error).
    ctx.shell = Snacks.terminal.focus(nil, { cwd = ctx.workspace, shell = waiting_shell(), auto_close = false })
    vim.cmd('wincmd t')
    vim.o.number, vim.o.relativenumber, vim.o.cursorline = true, true, true -- as LazyVim sets them
    local tabs = #vim.api.nvim_list_tabpages()
    local answer = open(LAUNCH, ctx.cli.waiting(ctx.workspace, LAUNCH))
    t.eq(answer.result, { opened = true })
    t.eq(#vim.api.nvim_list_tabpages(), tabs, 'no new tab page')
    local buf, win = vim.api.nvim_get_current_buf(), vim.api.nvim_get_current_win()
    ctx.agent = buf
    t.eq(vim.bo[buf].buftype, 'terminal')
    t.eq(vim.api.nvim_buf_get_name(buf), 'agents-toolkit://Claude')
    t.eq(vim.b[buf].snacks_terminal.id, 2, 'Snacks terminal number 2, after the shell')
    t.eq(vim.w[win].snacks_win.position, 'bottom')
    t.contains(vim.wo[win].winbar, '2: ')
    t.eq(vim.b[buf].term_title, 'Claude')
    t.eq({ vim.wo[win].number, vim.wo[win].relativenumber, vim.wo[win].cursorline, vim.wo[win].signcolumn },
      { false, false, false, 'no' }, 'a Snacks terminal\'s window options')
    t.eq(position(win)[1], position(ctx.shell.win)[1], 'in the panel row of the shell terminal')
    t.truthy(position(win)[2] > position(ctx.shell.win)[2], 'beside it')
    t.eq(vim.fn.jobwait({ vim.bo[buf].channel }, 0)[1], -1, 'the job runs')
    local marker = support.join(ctx.workspace, 'cli-started.txt')
    -- 30 s: the first start of a freshly copied executable can be slow (a virus scanner looks at it first).
    t.wait_for(function() return vim.fn.filereadable(marker) == 1 and #vim.fn.readfile(marker) > 0 end, 30000, marker)
    t.truthy(support.same_folder(vim.fn.readfile(marker)[1], ctx.workspace), 'the CLI runs in the folder')
    t.eq(#vim.tbl_filter(function(b) return vim.api.nvim_buf_get_name(b):find('term://', 1, true) == 1
      and vim.api.nvim_buf_get_name(b):find('agents-toolkit-cli', 1, true) ~= nil end, vim.api.nvim_list_bufs()), 0,
      'no term:// buffer of the agent is left by the rename')
  end)

  t.it('puts a second agent beside the first, and reports the user closing it', function()
    need_snacks()
    local first = vim.fn.win_findbuf(ctx.agent)[1]
    local from = #ctx.backend.messages
    t.eq(open(SECOND, ctx.cli.waiting(ctx.workspace, SECOND), 'Codex').result, { opened = true })
    local buf, win = vim.api.nvim_get_current_buf(), vim.api.nvim_get_current_win()
    t.eq(vim.api.nvim_buf_get_name(buf), 'agents-toolkit://Codex')
    t.eq(position(win)[1], position(first)[1], 'on the panel\'s row')
    t.neq(position(win)[2], position(first)[2], 'beside the first (Snacks stacks it next to the panel\'s first window)')
    vim.api.nvim_buf_delete(buf, { force = true })
    wait_tab_closed(SECOND, from)
    t.truthy(vim.api.nvim_win_is_valid(first), 'the first agent\'s window stays')
  end)

  t.it('goes to the agent on ide.focus, also after it was hidden', function()
    need_snacks()
    vim.cmd('wincmd t')
    t.eq(ctx.backend.ask('ide.focus', { launch = LAUNCH }).result, { shown = true })
    t.eq(vim.api.nvim_get_current_buf(), ctx.agent)
    t.eq(ctx.backend.ask('ide.focus', { launch = UNKNOWN }).result, { shown = false })
    local tabs = #vim.api.nvim_list_tabpages()
    require('agents_toolkit').status().terminals[1].panel:hide() -- as q does
    t.wait_for(function() return #vim.fn.win_findbuf(ctx.agent) == 0 end, 3000, 'the agent to hide')
    t.eq(vim.fn.jobwait({ vim.bo[ctx.agent].channel }, 0)[1], -1, 'a hidden agent keeps running')
    t.eq(ctx.backend.ask('ide.focus', { launch = LAUNCH }).result, { shown = true })
    local win = vim.api.nvim_get_current_win()
    t.eq(vim.api.nvim_win_get_buf(win), ctx.agent)
    t.eq(#vim.api.nvim_list_tabpages(), tabs, 'shown in the panel, not in a new tab page')
    t.eq(position(win)[1], position(ctx.shell.win)[1], 'back in the panel row')
  end)

  t.it('opens an agent only after a prompt ("Press ENTER") is answered', function()
    need_snacks()
    local get_mode = vim.api.nvim_get_mode
    vim.api.nvim_get_mode = function() return { mode = 'r', blocking = true } end -- the hit-enter prompt
    local id = ctx.backend.request('ide.open', { launch = PROMPTED, folder = ctx.workspace, title = 'Later',
      command = ctx.cli.waiting(ctx.workspace, PROMPTED) })
    local function answer()
      for _, message in ipairs(ctx.backend.messages) do
        if message.id == id and message.method == nil then
          return message
        end
      end
    end
    vim.wait(600)
    local waiting = answer() == nil and #agent_buffers() == 1
    vim.api.nvim_get_mode = get_mode
    t.truthy(waiting, 'no answer and no terminal while the prompt is up')
    t.wait_for(function() return answer() ~= nil end, 3000, 'the answer after the prompt')
    t.eq(answer().result, { opened = true })
    local buf = vim.api.nvim_get_current_buf()
    t.eq(vim.api.nvim_buf_get_name(buf), 'agents-toolkit://Later')
    local from = #ctx.backend.messages
    vim.api.nvim_buf_delete(buf, { force = true })
    wait_tab_closed(PROMPTED, from)
  end)

  t.it('lists the agent in a Snacks picker; confirming it focuses the agent', function()
    need_snacks()
    vim.cmd('wincmd t')
    local picker = require('agents_toolkit').pick()
    t.truthy(picker ~= nil, 'a picker opened')
    t.wait_for(function() return picker:count() == 1 end, 5000, 'the picker to list the agent')
    local item = picker:items()[1]
    t.eq({ item.title, item.state }, { 'Claude', 'running' })
    picker:action('confirm')
    t.wait_for(function() return vim.api.nvim_get_current_buf() == ctx.agent end, 3000, 'the agent to get the focus')
    t.truthy(picker.closed, 'the picker closed')
  end)

  t.it('reports its folders: tab pages and project roots', function()
    need_snacks()
    local other = support.temp_folder('other')
    local from = #ctx.backend.messages
    vim.cmd('tabnew')
    vim.cmd('tcd ' .. vim.fn.fnameescape(other))
    local added = ctx.backend.wait(function(m) return m.method == 'ide.folders' end, 3000, 'ide.folders', from)
    t.eq(#added.params.folders, 2)
    t.truthy(support.same_folder(added.params.folders[2], other))
    from = #ctx.backend.messages
    vim.cmd('tabclose')
    local removed = ctx.backend.wait(function(m) return m.method == 'ide.folders' end, 3000, 'ide.folders', from)
    t.eq(#removed.params.folders, 1)
    local project = support.temp_folder('project')
    vim.cmd('wincmd t | enew')
    _G.AGENTS_TOOLKIT_TEST_ROOTS[vim.api.nvim_get_current_buf()] = project
    from = #ctx.backend.messages
    vim.cmd('doautocmd BufEnter')
    local rooted = ctx.backend.wait(function(m) return m.method == 'ide.folders' end, 3000, 'ide.folders', from)
    t.truthy(support.same_folder(rooted.params.folders[2], project), 'LazyVim.root() of the window is sent')
  end)

  t.it('writes no agent command into a session', function()
    need_snacks()
    ctx.session = support.join(support.temp_folder('session'), 'Session.vim')
    vim.cmd('mksession! ' .. vim.fn.fnameescape(ctx.session))
    local text = table.concat(vim.fn.readfile(ctx.session), '\n')
    t.contains(text, 'agents-toolkit://Claude')
    t.falsy(text:find('agents-toolkit-cli', 1, true), 'the command is in the session')
    t.falsy(text:find('badd [^\n]*agents%-toolkit://'), 'the agent buffer is in the buffer list')
  end)

  t.it('attaches again after the connection drops, with the launch it still runs', function()
    need_snacks()
    local from = #ctx.backend.messages
    ctx.backend.drop()
    local attach = ctx.backend.wait(function(m) return m.method == 'ide.attach' end, 6000, 'a new ide.attach', from)
    t.eq(attach.params.launches, { LAUNCH })
    t.wait_for(function() return require('agents_toolkit').status().state == 'attached' end, 3000, 'attached')
  end)

  t.it('closes the Snacks terminal and reports ide.tabClosed when the process ends; the shell stays', function()
    need_snacks()
    vim.cmd('wincmd t')
    local windows = tab_windows()
    local from = #ctx.backend.messages
    t.eq(open(EXITING, ctx.cli.exiting(), 'Quick').result, { opened = true })
    local buf = vim.api.nvim_get_current_buf()
    wait_tab_closed(EXITING, from)
    t.wait_for(function() return not vim.api.nvim_buf_is_valid(buf) end, 3000, 'the buffer to go')
    t.wait_for(function() return #tab_windows() == #windows end, 3000, 'its window to close')
    t.truthy(ctx.shell:valid(), 'the shell terminal stays')
    t.eq(#agent_buffers(), 1, 'only the first agent is left')
  end)

  t.it('answers ide.close first, closes the agent and quits when nothing is unsaved', function()
    need_snacks()
    local job = vim.bo[ctx.agent].channel
    local from = #ctx.backend.messages
    local answer, answered_at = ctx.backend.ask('ide.close', { launch = LAUNCH })
    t.eq(answer.result, { closing = true })
    local _, closed_at = wait_tab_closed(LAUNCH, from)
    t.truthy(answered_at < closed_at, 'the answer comes before ide.tabClosed')
    t.falsy(vim.api.nvim_buf_is_valid(ctx.agent))
    t.wait_for(function() return vim.fn.jobwait({ job }, 0)[1] ~= -1 end, 5000, 'the job to end')
    t.eq(ctx.quits, 1)
    t.eq(#agent_buffers(), 0)
    t.truthy(ctx.shell:valid(), 'the shell terminal stays')
  end)

  t.it('keeps Neovim open on ide.close while a buffer has unsaved changes', function()
    need_snacks()
    t.eq(open(UNSAVED, ctx.cli.waiting(ctx.workspace, UNSAVED)).result, { opened = true })
    vim.cmd('wincmd t | enew')
    vim.api.nvim_buf_set_lines(0, 0, -1, false, { 'not saved' })
    local modified = vim.api.nvim_get_current_buf()
    local told = #ctx.told
    local from = #ctx.backend.messages
    t.eq(ctx.backend.ask('ide.close', { launch = UNSAVED }).result, { closing = true })
    wait_tab_closed(UNSAVED, from)
    t.eq(ctx.quits, 1, 'no second quit')
    t.eq(#ctx.told, told + 1)
    t.contains(ctx.told[#ctx.told], '1 buffer has unsaved changes ([No Name])')
    vim.api.nvim_buf_delete(modified, { force = true })
  end)

  t.it('answers closing false for a launch it does not run', function()
    need_snacks()
    t.eq(ctx.backend.ask('ide.close', { launch = UNKNOWN }).result, { closing = false })
    t.eq(ctx.quits, 1)
  end)

  t.it('restores no agent terminal from a session', function()
    need_snacks()
    vim.cmd('silent source ' .. vim.fn.fnameescape(ctx.session))
    t.wait_for(function() return #agent_buffers() == 0 end, 3000, 'the restored agent buffer to go')
    t.eq(#agent_terminals(), 0, 'agent terminals after the session')
    local logged = vim.tbl_filter(function(line) return line:find('were not restored', 1, true) ~= nil end,
      require('agents_toolkit').logger().lines())
    t.eq(#logged, 1)
  end)

  t.it('stops its agents and leaves no terminal at VimLeavePre', function()
    need_snacks()
    vim.cmd('cd ' .. vim.fn.fnameescape(ctx.workspace))
    t.eq(open(AT_EXIT, ctx.cli.waiting(ctx.workspace, AT_EXIT)).result, { opened = true })
    local buf = vim.api.nvim_get_current_buf()
    local job = vim.bo[buf].channel
    vim.api.nvim_exec_autocmds('VimLeavePre', { group = 'agents_toolkit' })
    t.falsy(vim.api.nvim_buf_is_valid(buf))
    t.wait_for(function() return vim.fn.jobwait({ job }, 0)[1] ~= -1 end, 5000, 'the job to end')
    t.eq(require('agents_toolkit').status().state, 'not started')
    t.eq(#agent_terminals(), 0)
  end)

  t.it('connects by itself in LazyVim with a UI (a TUI in a terminal job)', function()
    need_snacks()
    if support.windows then
      -- A headless Neovim on Windows passes a terminal job's output to its own console: the TUI's escape sequences
      -- would land in the test output.
      t.skip('Windows: a terminal job\'s output reaches the console of a headless Neovim')
    end
    local from = #ctx.backend.messages
    vim.cmd('tabnew')
    local exited = nil
    local snacks = support.snacks_folder(_G.AGENTS_TOOLKIT_PLUGIN_ROOT)
    local job = vim.fn.jobstart({ vim.v.progpath, '--clean', '-n', '-i', 'NONE', '--cmd',
      'lua vim.opt.packpath:prepend([[' .. ctx.site .. ']]); vim.opt.rtp:prepend([[' .. snacks .. ']])',
      '--cmd', 'lua ' .. support.FAKE_LAZYVIM:gsub('\n', ' ') }, {
      term = true,
      cwd = ctx.workspace,
      env = { NVIM = '' },
      on_exit = function() exited = true end,
    })
    t.truthy(job > 0, 'the TUI started')
    local attach = ctx.backend.wait(function(m) return m.method == 'ide.attach' end, 10000, 'the TUI\'s attach', from)
    t.eq(attach.params.app, 'neovim')
    t.neq(attach.params.pid, vim.fn.getpid())
    vim.fn.jobstop(job)
    t.wait_for(function() return exited end, 5000, 'the TUI to end')
    vim.cmd('bwipeout!')
  end)

  t.it('cleans up', function()
    need_snacks()
    for _, buf in ipairs(vim.api.nvim_list_bufs()) do
      if vim.api.nvim_buf_is_valid(buf) and vim.bo[buf].buftype == 'terminal' then
        pcall(vim.api.nvim_buf_delete, buf, { force = true })
      end
    end
    ctx.backend.close()
    vim.fn.delete(ctx.workspace, 'rf')
    vim.fn.delete(ctx.data, 'rf')
  end)
end)
