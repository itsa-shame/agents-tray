-- The loader (loader/agents-toolkit-launcher.lua) in child Neovims, each with a home of its own (XDG_* folders), the
-- plugin installed as the tray installs it: the package in <data>/site/pack/agents-toolkit/start/agents-toolkit-launcher and
-- the loader as <data>/site/plugin/agents-toolkit-launcher.lua.
local t = require('harness')
local support = require('support')

local root = _G.AGENTS_TOOLKIT_PLUGIN_ROOT
local ctx = {}

--- A startup like lazy.nvim's with LazyVim (lazy/core/config.lua, loader.lua): the module cache on (vim.loader),
--- plugins off, snacks.nvim on 'runtimepath' ($AGENTS_TOOLKIT_TEST_SNACKS) and the LazyVim global (a fake),
--- 'packpath' reset to $VIMRUNTIME,
--- 'runtimepath' reset to the config folder, <data>/site, $VIMRUNTIME, Neovim's lib folder and the config's after/;
--- then lazy sources the plugin/ files of every entry but after/ ($VIMRUNTIME's left out here: it does not matter).
local LAZY_INIT = [[
vim.loader.enable()
vim.go.loadplugins = false
local config, data = vim.fn.stdpath('config'), vim.fn.stdpath('data')
local lib = vim.fn.fnamemodify(vim.v.progpath, ':p:h:h') .. '/lib/nvim'
vim.go.packpath = vim.env.VIMRUNTIME
local entries = { config, data .. '/site', vim.env.VIMRUNTIME, lib, config .. '/after' }
if (vim.env.AGENTS_TOOLKIT_TEST_SNACKS or '') ~= '' then
  table.insert(entries, 2, vim.env.AGENTS_TOOLKIT_TEST_SNACKS)
end
vim.go.runtimepath = table.concat(entries, ',')
]] .. support.FAKE_LAZYVIM .. [[
for _, path in ipairs(vim.opt.runtimepath:get()) do
  if not path:find('after/?$') and path ~= vim.env.VIMRUNTIME then
    for _, file in ipairs(vim.fn.glob(path .. '/plugin/**/*.lua', false, true)) do
      vim.cmd.source(vim.fn.fnameescape(file))
    end
  end
end
]]

--- What the child reports, as JSON in $AGENTS_TOOLKIT_TEST_REPORT; $AGENTS_TOOLKIT_TEST_START starts the helper first.
local REPORT = [[
local function comparable(path)
  local text = path:gsub('\\', '/'):gsub('/+$', '')
  return vim.fn.has('win32') == 1 and text:lower() or text
end
local package = comparable(vim.fn.stdpath('data') .. '/site/pack/agents-toolkit/start/agents-toolkit-launcher')
local in_rtp = 0
for _, path in ipairs(vim.opt.runtimepath:get()) do
  if comparable(path) == package then in_rtp = in_rtp + 1 end
end
local scripts = vim.tbl_map(function(script) return comparable(script.name) end, vim.fn.getscriptinfo())
local ok, plugin = pcall(require, 'agents_toolkit')
local source = ok and comparable(debug.getinfo(plugin.start, 'S').source:sub(2)) or vim.NIL
if ok and vim.env.AGENTS_TOOLKIT_TEST_START == '1' then plugin.start() end
vim.fn.writefile({ vim.json.encode({
  loaded = vim.g.loaded_agents_toolkit == true, in_rtp = in_rtp, scripts = scripts, source = source, package = package,
  packpath = comparable(vim.o.packpath), runtime = comparable(vim.env.VIMRUNTIME), errmsg = vim.v.errmsg,
}) }, vim.env.AGENTS_TOOLKIT_TEST_REPORT)
]]

local function write(path, text)
  vim.fn.writefile(vim.split(text, '\n'), path)
  return path
end

--- A home for a child Neovim: its environment and its stdpath('data').
local function new_home(name, extra)
  local home = support.temp_folder('home-' .. name)
  local env = vim.tbl_extend('force', {
    XDG_DATA_HOME = support.join(home, 'data'),
    XDG_CONFIG_HOME = support.join(home, 'config'),
    XDG_STATE_HOME = support.join(home, 'state'),
    XDG_CACHE_HOME = support.join(home, 'cache'),
    AGENTS_TOOLKIT_TEST_REPORT = support.join(home, 'report.json'),
    NVIM = '',
  }, extra or {})
  local probe = write(support.join(home, 'stdpath.lua'), [[io.stdout:write(vim.fn.stdpath('data'))]])
  local result = vim.system({ vim.v.progpath, '--headless', '--clean', '-l', probe }, { env = env, text = true }):wait()
  assert(result.code == 0 and result.stdout ~= '', 'stdpath: ' .. tostring(result.stderr))
  return { env = env, data = result.stdout, site = support.join(result.stdout, 'site'), report = env.AGENTS_TOOLKIT_TEST_REPORT }
end

local function child_command(init, keep)
  local command = { vim.v.progpath, '--headless', '-n', '-i', 'NONE', '-u', init, '-c',
    'luafile ' .. vim.fn.fnameescape(ctx.report_script) }
  if not keep then
    vim.list_extend(command, { '-c', 'qa!' })
  end
  return command
end

local function run(home, init)
  return vim.system(child_command(init, false), { env = home.env, text = true }):wait(20000)
end

local function read_report(home)
  t.wait_for(function() return vim.fn.filereadable(home.report) == 1 end, 10000, 'the child\'s report')
  return vim.json.decode(table.concat(vim.fn.readfile(home.report), '\n'))
end

local function has_script(report, suffix)
  for _, name in ipairs(report.scripts) do
    if name:sub(-#suffix) == suffix then
      return true
    end
  end
  return false
end

local LOADER = 'site/plugin/agents-toolkit-launcher.lua'
local ENTRY = 'pack/agents-toolkit/start/agents-toolkit-launcher/plugin/agents_toolkit.lua'

t.describe('loader', function()
  t.it('prepares the scripts', function()
    local folder = support.temp_folder('loader-scripts')
    ctx.lazy_init = write(support.join(folder, 'lazy-init.lua'), LAZY_INIT)
    ctx.report_script = write(support.join(folder, 'report.lua'), REPORT)
  end)

  t.it('loads the plugin in a lazy.nvim-like startup, and it attaches to the backend', function()
    local snacks = support.snacks_folder(root)
    if snacks == nil then
      t.skip('no snacks.nvim in .tests/snacks.nvim (scripts/ci-linux.sh clones it)')
    end
    local data = support.data_folder()
    local backend = support.backend(support.endpoint(data))
    local home = new_home('lazy', { AGENTS_TOOLKIT_DATA = data, AGENTS_TOOLKIT_TEST_START = '1', AGENTS_TOOLKIT_TEST_SNACKS = snacks })
    support.install(root, home.site)
    support.install_loader(root, home.site)
    local child = vim.system(child_command(ctx.lazy_init, true), { env = home.env, text = true })
    local ok, err = pcall(function()
      local report = read_report(home)
      t.eq(report.packpath, report.runtime, '\'packpath\' is only $VIMRUNTIME, as lazy.nvim leaves it')
      t.truthy(report.loaded, 'the plugin loaded')
      t.eq(report.in_rtp, 1, 'the package is on \'runtimepath\' once')
      t.truthy(has_script(report, LOADER), 'the loader ran')
      t.truthy(has_script(report, ENTRY), 'the package\'s entry ran')
      t.truthy(report.source:find(report.package, 1, true) == 1, 'modules come from the package: ' .. report.source)
      t.eq(report.errmsg, '')
      local attach = backend.wait(function(m) return m.method == 'ide.attach' end, 10000, 'the child\'s attach')
      t.eq(attach.params.pid, child.pid)
      t.eq(attach.params.app, 'neovim')
    end)
    child:kill(15)
    child:wait(5000)
    backend.close()
    assert(ok, err)
  end)

  t.it('loads the plugin once in plain Neovim (the start package finds it loaded)', function()
    local home = new_home('plain')
    support.install(root, home.site)
    support.install_loader(root, home.site)
    local result = run(home, 'NORC')
    t.eq(result.code, 0, result.stderr)
    local report = read_report(home)
    t.truthy(report.loaded)
    t.eq(report.in_rtp, 1, 'the package is on \'runtimepath\' once')
    t.truthy(has_script(report, LOADER), 'the loader ran')
    t.truthy(has_script(report, ENTRY), 'the entry ran')
    t.truthy(report.source:find(report.package, 1, true) == 1, report.source)
    t.eq(report.errmsg, '')
  end)

  t.it('does nothing, quietly, when the package is not installed', function()
    local home = new_home('missing')
    support.install_loader(root, home.site)
    local result = run(home, 'NORC')
    t.eq(result.code, 0, result.stderr)
    local report = read_report(home)
    t.falsy(report.loaded)
    t.truthy(has_script(report, LOADER), 'the loader ran')
    t.eq(report.in_rtp, 0)
    t.eq(report.errmsg, '')
    t.falsy((result.stderr or ''):find('E%d+:'), result.stderr)
  end)

  t.it('is needed: without it a lazy.nvim-like startup never loads the package', function()
    local home = new_home('lazy-without-loader')
    support.install(root, home.site)
    local result = run(home, ctx.lazy_init)
    t.eq(result.code, 0, result.stderr)
    local report = read_report(home)
    t.falsy(report.loaded)
    t.falsy(has_script(report, ENTRY))
  end)
end)
