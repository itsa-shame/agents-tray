-- Small units: the launch registry, the terminal host's pure rules, autostart, the log, the version text.
local t = require('harness')
local autostart = require('agents_toolkit.autostart')
local log = require('agents_toolkit.core.log')
local registry_module = require('agents_toolkit.core.ide.registry')
local terminal = require('agents_toolkit.host.terminal')
local tray_run = require('agents_toolkit.core.ide.tray_run')

t.describe('registry', function()
  t.it('keeps launches in order and forgets a closed terminal', function()
    local registry = registry_module.new()
    local a, b = { name = 'a' }, { name = 'b' }
    registry.add('1', a)
    registry.add('2', b)
    t.eq(registry.ids(), { '1', '2' })
    t.truthy(registry.knows('1'))
    t.eq(registry.terminal_of('2'), b)
    local ids = registry.ids()
    t.eq(registry.remove(a), { '1' })
    t.eq(ids, { '1', '2' }, 'an earlier list stays as it was')
    t.eq(registry.ids(), { '2' })
    t.eq(registry.remove(a), {})
    t.falsy(registry.knows('1'))
  end)
end)

t.describe('tray run', function()
  t.it('accepts only the tray\'s CLI by an absolute path with run', function()
    t.truthy(tray_run.is_tray_run({ 'C:\\Tray\\agents-toolkit-cli.exe', 'run', '--launch', 'x' }, 'windows'))
    t.truthy(tray_run.is_tray_run({ '\\\\server\\share\\Agents-Toolkit-CLI.exe', 'run' }, 'windows'))
    t.truthy(tray_run.is_tray_run({ '/opt/tray/agents-toolkit-cli', 'run' }, 'linux'))
    t.falsy(tray_run.is_tray_run({ '/opt/tray/agents-toolkit-cli.sh', 'run' }, 'linux'))
    t.falsy(tray_run.is_tray_run({ 'C:\\Tray\\agents-toolkit-cli.exe', 'Run' }, 'windows'))
    t.falsy(tray_run.is_tray_run({ 'C:\\Tray\\agents-toolkit-cli.exe' }, 'windows'))
    t.falsy(tray_run.is_tray_run({ 'Tray\\agents-toolkit-cli.exe', 'run' }, 'windows'))
    t.falsy(tray_run.is_tray_run({ '/opt/tray/agents-toolkit-cli', 'run' }, 'windows'))
  end)
end)

t.describe('terminal rules', function()
  t.it('names a buffer after its title, and numbers a taken name', function()
    local taken = {}
    local function exists(name) return taken[name] == true end
    t.eq(terminal.buffer_name('Claude', exists), 'agents-toolkit://Claude')
    taken['agents-toolkit://Claude'] = true
    t.eq(terminal.buffer_name('Claude', exists), 'agents-toolkit://Claude (2)')
    taken['agents-toolkit://Claude (2)'] = true
    t.eq(terminal.buffer_name('Claude', exists), 'agents-toolkit://Claude (3)')
    t.eq(terminal.buffer_name('a\nb\tc', exists), 'agents-toolkit://a b c')
  end)

  t.it('lists the buffers :qa asks about, not scratch or terminal buffers', function()
    local types = { [1] = '', [2] = 'nofile', [3] = 'terminal', [4] = 'acwrite', [5] = 'prompt', [6] = '' }
    local infos = {
      { bufnr = 1, name = vim.fn.getcwd() .. '/notes.md' },
      { bufnr = 2, name = 'scratch' },
      { bufnr = 3, name = 'agents-toolkit://Claude' },
      { bufnr = 4, name = 'remote://file' },
      { bufnr = 5, name = 'prompt' },
      { bufnr = 6, name = '' },
    }
    t.eq(terminal.unsaved_names(infos, function(buf) return types[buf] end), { 'notes.md', 'remote://file', '[No Name]' })
  end)

  t.it('enters Terminal mode only from Normal or Terminal mode', function()
    for _, mode in ipairs({ 'n', 'nt', 't' }) do
      t.truthy(terminal.enters_terminal_mode(mode), mode)
    end
    for _, mode in ipairs({ 'i', 'v', 'V', 'c', 'no', 'R', 's' }) do
      t.falsy(terminal.enters_terminal_mode(mode), mode)
    end
  end)
end)

t.describe('autostart', function()
  local ready = { has_ui = true, supported = true, very_lazy_done = true }
  local function with(changes) return vim.tbl_extend('force', ready, changes) end

  t.it('starts in LazyVim once VeryLazy fired, with a UI', function()
    t.eq(autostart.decide(ready), 'start')
    t.eq(autostart.decide(with({ autostart = true })), 'start')
  end)

  t.it('waits for VeryLazy, then for a UI', function()
    t.eq(autostart.decide(with({ very_lazy_done = false, supported = false })), 'wait-very-lazy')
    t.eq(autostart.decide(with({ has_ui = false })), 'wait-ui')
  end)

  t.it('stays off outside LazyVim, nested, or when turned off', function()
    t.eq(autostart.decide(with({ supported = false })), 'no-lazyvim')
    t.eq(autostart.decide(with({ nested = true })), 'nested')
    t.eq(autostart.decide(with({ autostart = false })), 'off')
    t.eq(autostart.decide(with({ autostart = 0 })), 'off')
  end)
end)

t.describe('log', function()
  t.it('keeps the last entries with their level', function()
    local logger = log.new(3, function() return 'T' end)
    for index = 1, 5 do
      logger.info('entry ' .. index)
    end
    logger.error('broken')
    t.eq(logger.lines(), { 'T INFO  entry 4', 'T INFO  entry 5', 'T ERROR broken' })
    t.eq(#logger.entries(), 3)
  end)
end)

t.describe('ide version', function()
  t.it('sends major.minor.patch, with a development build\'s tag', function()
    local agents_toolkit = require('agents_toolkit')
    t.eq(agents_toolkit.ide_version({ major = 0, minor = 11, patch = 4 }), '0.11.4')
    t.eq(agents_toolkit.ide_version({ major = 0, minor = 12, patch = 0, prerelease = 'dev' }), '0.12.0-dev')
    t.truthy(agents_toolkit.ide_version():match('^%d+%.%d+%.%d+'))
  end)
end)
