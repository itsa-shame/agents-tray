local t = require('harness')
local fakes = require('fakes')
local helper_module = require('agents_toolkit.core.ide.helper')
local peer_module = require('agents_toolkit.core.rpc.peer')

local LAUNCH = '0123456789abcdef0123456789abcdef'
local OTHER = 'fedcba9876543210fedcba9876543210'
local FOLDER = '/home/user/Projects/site'
local CLI = '/opt/agents-toolkit/agents-toolkit-cli'

local timeline, transport, host, workspace, logger, helper, peer, quits, told, clock

local function open_params(overrides)
  return vim.tbl_extend('force', {
    launch = LAUNCH,
    folder = FOLDER,
    title = 'Claude',
    command = { CLI, 'run', '--cwd', FOLDER, '--launch', LAUNCH },
  }, overrides or {})
end

local next_id = 100
--- Sends the backend's request and returns the helper's answer (its result or error).
local function ask(method, params)
  next_id = next_id + 1
  transport.receive({ jsonrpc = '2.0', id = next_id, method = method, params = params })
  for _, message in ipairs(transport.messages()) do
    if message.id == next_id then
      return message.result, message.error
    end
  end
  error('no answer to ' .. method)
end

local function new_helper(os, quit)
  transport = fakes.transport(timeline)
  helper = helper_module.new({
    pid = 4242,
    plugin_version = '2.0.0',
    ide_version = '0.11.4',
    os = os or 'linux',
    host = host,
    workspace = workspace,
    logger = logger,
    clock = clock,
    quit = quit or function()
      quits = quits + 1
      timeline[#timeline + 1] = 'quit'
    end,
    notify_user = function(text, level) told[#told + 1] = { text = text, level = level } end,
  })
  peer = peer_module.new(transport, fakes.clock(), logger)
  helper.configure(peer)
end

t.describe('helper', function()
  t.before_each(function()
    timeline, quits, told, clock = {}, 0, {}, fakes.clock()
    host = fakes.host(timeline)
    workspace, logger = fakes.workspace({ FOLDER }), fakes.logger()
    new_helper()
  end)

  t.it('says who it is in ide.attach', function()
    t.eq(helper.attach_params(), {
      protocol = 1, app = 'neovim', pid = 4242, plugin = '2.0.0', ide = '0.11.4', folders = { FOLDER }, launches = {},
    })
  end)

  t.it('opens a launch\'s terminal and remembers it', function()
    local result = ask('ide.open', open_params())
    t.eq(result, { opened = true })
    t.eq(#host.opened, 1)
    t.eq(host.opened[1].open, { launch = LAUNCH, folder = FOLDER, title = 'Claude', command = open_params().command })
    t.eq(helper.attach_params().launches, { LAUNCH })
  end)

  t.it('waits with ide.open while Neovim shows a prompt, then opens and answers', function()
    helper.attached(peer, helper.attach_params())
    local ready = false
    host.ready = function() return ready end
    next_id = next_id + 1
    transport.receive({ jsonrpc = '2.0', id = next_id, method = 'ide.open', params = open_params() })
    clock.advance(1000)
    t.eq(#host.opened, 0, 'not while the prompt is up')
    t.eq(#vim.tbl_filter(function(m) return m.id == next_id end, transport.messages()), 0, 'no answer yet')
    ready = true
    clock.advance(helper_module.OPEN_POLL_MS)
    t.eq(#host.opened, 1)
    t.eq(transport.last(), { jsonrpc = '2.0', id = next_id, result = { opened = true } })
    t.truthy(logger.has('A prompt is up'))
  end)

  t.it('opens anyway when the prompt stays up too long, and not at all when the connection ended', function()
    helper.attached(peer, helper.attach_params())
    host.ready = function() return false end
    next_id = next_id + 1
    transport.receive({ jsonrpc = '2.0', id = next_id, method = 'ide.open', params = open_params() })
    clock.advance(helper_module.OPEN_WAIT_MS + helper_module.OPEN_POLL_MS)
    t.eq(#host.opened, 1, 'opened after the longest wait')
    transport.receive({ jsonrpc = '2.0', id = next_id + 1, method = 'ide.open',
      params = open_params({ launch = OTHER, command = { CLI, 'run' } }) })
    helper.attached(nil)
    clock.advance(helper_module.OPEN_WAIT_MS * 2)
    t.eq(#host.opened, 1, 'the second never opens')
  end)

  t.it('shows a launch it already runs instead of opening it twice', function()
    ask('ide.open', open_params())
    t.eq(ask('ide.open', open_params()), { opened = true })
    t.eq(#host.opened, 1)
    t.eq(timeline[#timeline - 1], 'focus ' .. LAUNCH)
  end)

  t.it('gives the default title to a launch without one', function()
    ask('ide.open', open_params({ title = vim.NIL }))
    t.eq(host.opened[1].open.title, 'Agent')
  end)

  t.it('answers folderNotOpen for a folder that is not open here, quietly', function()
    local result = ask('ide.open', open_params({ folder = '/home/user/other' }))
    t.eq({ result.opened, result.reason }, { false, 'folderNotOpen' })
    t.contains(result.message, '/home/user/other')
    t.eq(#told, 0)
  end)

  t.it('matches folders case aside on Windows', function()
    workspace.set({ 'C:\\Users\\user\\Projects\\site' })
    new_helper('windows')
    local command = { 'C:\\Tray\\AGENTS-TOOLKIT-CLI.EXE', 'run' }
    t.eq(ask('ide.open', open_params({ folder = 'c:/users/user/projects/SITE/', command = command })), { opened = true })
  end)

  t.it('refuses what is not a launch of the tray\'s CLI, and tells the user', function()
    local cases = {
      { launch = 'ABC' },
      { launch = LAUNCH:upper() },
      { command = { 'agents-toolkit-cli', 'run' } },
      { command = { '/usr/bin/bash', 'run' } },
      { command = { CLI, 'login' } },
      { command = { CLI } },
      { command = {} },
      { command = 'agents-toolkit-cli run' },
      { folder = '' },
      { title = 7 },
    }
    for _, overrides in ipairs(cases) do
      local result = ask('ide.open', open_params(overrides))
      t.eq({ result.opened, result.reason }, { false, 'refused' }, vim.inspect(overrides))
    end
    t.eq(ask('ide.open', 'not an object').reason, 'refused')
    t.eq(#host.opened, 0)
    t.eq(#told, #cases + 1)
    t.contains(told[1].text, 'Agents Toolkit: the agent did not start.')
    t.eq(told[1].level, vim.log.levels.ERROR)
  end)

  t.it('answers failed when Neovim cannot open the terminal', function()
    host.fail_open = 'E344: Can\'t find directory'
    local result = ask('ide.open', open_params())
    t.eq({ result.opened, result.reason }, { false, 'failed' })
    t.contains(result.message, 'E344')
    t.eq(helper.attach_params().launches, {})
    t.eq(#told, 1)
  end)

  t.it('shows a launch it runs on ide.focus, and only that', function()
    ask('ide.open', open_params())
    t.eq(ask('ide.focus', { launch = LAUNCH }), { shown = true })
    t.eq(timeline[#timeline - 1], 'focus ' .. LAUNCH)
    t.eq(ask('ide.focus', { launch = OTHER }), { shown = false })
    host.focus_result = false
    t.eq(ask('ide.focus', { launch = LAUNCH }), { shown = false })
    local _, err = ask('ide.focus', {})
    t.eq(err.code, -32602)
  end)

  t.it('answers ide.close first, then closes the tab and quits when nothing is unsaved', function()
    helper.attached(peer, helper.attach_params())
    ask('ide.open', open_params())
    local result = ask('ide.close', { launch = LAUNCH })
    t.eq(result, { closing = true })
    local from = #timeline - 4
    t.eq(vim.list_slice(timeline, from), {
      'sent {"closing":true}', 'close ' .. LAUNCH, 'sent ide.tabClosed', 'unsaved?', 'quit',
    })
    t.eq(quits, 1)
    t.eq(transport.of('ide.tabClosed')[1].params, { launch = LAUNCH })
  end)

  t.it('keeps Neovim open on ide.close when a buffer has unsaved changes, and says so', function()
    ask('ide.open', open_params())
    host.unsaved = { 'notes.md', 'src/main.lua' }
    t.eq(ask('ide.close', { launch = LAUNCH }), { closing = true })
    t.eq(quits, 0)
    t.eq(timeline[#timeline - 1], 'close ' .. LAUNCH)
    t.eq(#told, 1)
    t.contains(told[1].text, 'Neovim stays open: 2 buffers have unsaved changes (notes.md, src/main.lua)')
    t.eq(told[1].level, vim.log.levels.WARN)
  end)

  t.it('says so when :qa itself does not quit', function()
    new_helper('linux', function() error('E37: No write since last change', 0) end)
    ask('ide.open', open_params())
    ask('ide.close', { launch = LAUNCH })
    t.contains(told[1].text, 'Neovim did not quit: E37')
  end)

  t.it('answers closing false for a launch it does not run, and does nothing', function()
    t.eq(ask('ide.close', { launch = OTHER }), { closing = false })
    t.eq(quits, 0)
    local _, err = ask('ide.close', { launch = 3 })
    t.eq(err.code, -32602)
  end)

  t.it('reports a closed tab only while attached', function()
    ask('ide.open', open_params())
    host.exit(host.opened[1])
    t.eq(helper.attach_params().launches, {})
    t.eq(#transport.of('ide.tabClosed'), 0)
    t.truthy(logger.has('The tab of launch ' .. LAUNCH .. ' closed.'))
  end)

  t.it('reports folders and closed tabs once attached, and nothing after the connection ended', function()
    local sent = helper.attach_params()
    helper.attached(peer, sent)
    workspace.set({ FOLDER })
    t.eq(#transport.of('ide.folders'), 0) -- the same list: nothing to say
    workspace.set({ FOLDER, '/home/user/other' })
    t.eq(transport.of('ide.folders')[1].params, { folders = { FOLDER, '/home/user/other' } })
    ask('ide.open', open_params())
    host.exit(host.opened[1])
    t.eq(transport.of('ide.tabClosed')[1].params, { launch = LAUNCH })
    helper.attached(nil)
    workspace.set({ FOLDER })
    t.eq(#transport.of('ide.folders'), 1)
  end)

  t.it('reports at once what changed while the attach was on its way', function()
    ask('ide.open', open_params())
    local sent = helper.attach_params()
    host.exit(host.opened[1])
    workspace.list = { '/home/user/other' }
    helper.attached(peer, sent)
    t.eq(transport.of('ide.folders')[1].params, { folders = { '/home/user/other' } })
    t.eq(transport.of('ide.tabClosed')[1].params, { launch = LAUNCH })
  end)

  t.it('stops reporting once disposed', function()
    helper.attached(peer, helper.attach_params())
    helper.dispose()
    workspace.set({ '/x' })
    t.eq(#transport.of('ide.folders'), 0)
  end)
end)
