-- The LazyVim parts: detection, the picker, the keys, the lualine component, the folders with project roots.
local t = require('harness')
local fake_snacks = require('fake_snacks')
local keys = require('agents_toolkit.host.keys')
local lazyvim = require('agents_toolkit.host.lazyvim')
local lualine = require('agents_toolkit.host.lualine')
local paths = require('agents_toolkit.core.paths')
local picker = require('agents_toolkit.host.picker')
local tabs = require('agents_toolkit.host.tabs')

local os = paths.current_os()

--- Runs `body` with globals and loaded modules replaced, then puts them back.
local function with(globals, modules, body)
  local saved_globals, saved_modules = {}, {}
  for name, value in pairs(globals) do
    saved_globals[name] = rawget(_G, name)
    rawset(_G, name, value)
  end
  for name, value in pairs(modules) do
    saved_modules[name] = package.loaded[name]
    package.loaded[name] = value
  end
  local ok, err = pcall(body)
  for name in pairs(globals) do
    rawset(_G, name, saved_globals[name])
  end
  for name in pairs(modules) do
    package.loaded[name] = saved_modules[name]
  end
  assert(ok, err)
end

--- A fake LazyVim: LazyVim.root.get({ buf }) gives `roots[buf]` (or the working folder), as root() does.
local function fake_lazyvim(roots)
  local root = setmetatable({
    get = function(opts)
      return roots[opts and opts.buf] or vim.fn.getcwd()
    end,
  }, { __call = function(self, opts) return self.get(opts) end })
  return { root = root }
end

t.describe('lazyvim', function()
  t.it('works only with LazyVim and Snacks\' terminal, and says what is missing', function()
    with({ LazyVim = false, Snacks = false }, { snacks = false }, function()
      rawset(_G, 'LazyVim', nil)
      rawset(_G, 'Snacks', nil)
      local ok, reason = lazyvim.check()
      t.falsy(ok)
      t.contains(reason, 'not LazyVim')
    end)
    with({ LazyVim = fake_lazyvim({}), Snacks = { terminal = {} } }, {}, function()
      local ok, reason = lazyvim.check()
      t.falsy(ok)
      t.contains(reason, 'Snacks')
    end)
    with({ LazyVim = fake_lazyvim({}), Snacks = fake_snacks.new() }, {}, function()
      t.truthy(lazyvim.check())
    end)
  end)

  t.it('asks LazyVim for a buffer\'s project root, quietly', function()
    with({ LazyVim = fake_lazyvim({ [7] = '/home/user/project' }) }, {}, function()
      t.eq(lazyvim.root(7), '/home/user/project')
    end)
    with({ LazyVim = { root = { get = function() error('broken') end } } }, {}, function()
      t.eq(lazyvim.root(1), nil)
    end)
  end)

  t.it('knows whether lazy.nvim has fired VeryLazy', function()
    local saved = vim.g.did_very_lazy
    with({}, { lazy = {} }, function()
      vim.g.did_very_lazy = nil
      t.falsy(lazyvim.very_lazy_done())
      vim.g.did_very_lazy = true
      t.truthy(lazyvim.very_lazy_done())
    end)
    vim.g.did_very_lazy = saved
  end)

  t.it('sends the project roots with the working folders, each once', function()
    local base = paths.full(vim.fn.tempname(), os)
    vim.fn.mkdir(base .. '/project', 'p')
    base = vim.uv.fs_realpath(base) or base -- macOS's temporary folder is behind a link (/var -> /private/var)
    local project = paths.full(base .. '/project', os)
    vim.cmd('silent! tabonly! | silent! only! | enew! | cd ' .. vim.fn.fnameescape(base))
    local roots = { [vim.api.nvim_get_current_buf()] = project }
    local function root(buf) return roots[buf] end
    t.eq(tabs.folders(os, root), { base, project })
    vim.cmd('tabnew | tcd ' .. vim.fn.fnameescape(project))
    t.eq(tabs.folders(os, root), { base, project }, 'a tab page in the root adds nothing new')
    vim.cmd('silent! tabonly!')
  end)

  t.it('lists the agents in a picker; <CR> shows one, <C-x> stops one', function()
    local agents = {
      { title = 'Claude', folder = '/home/user/site', launch = '1' },
      { title = 'Codex', folder = '/home/user/api', launch = '2' },
    }
    local focused, stopped = {}, {}
    local host = {
      terminals = function() return vim.tbl_filter(function(a) return not stopped[a.launch] end, agents) end,
      visible = function(agent) return agent.launch == '1' end,
      focus = function(agent) focused[#focused + 1] = agent.launch end,
      close = function(agent) stopped[agent.launch] = true end,
    }
    local snacks = fake_snacks.new()
    local opened = picker.open(snacks, host)
    local opts = opened.opts
    t.eq(opts.source, 'agents_toolkit')
    t.eq(opts.layout, { preset = 'select' })
    local items = opts.finder()
    t.eq(#items, 2)
    t.eq({ items[1].title, items[1].state, items[2].state }, { 'Claude', 'running', 'hidden' })
    t.eq(opts.format(items[2])[1], { 'Codex', 'SnacksPickerLabel' })
    t.eq(opts.win.input.keys['<c-x>'][1], 'agents_toolkit_stop')
    opts.actions.agents_toolkit_stop(opened, items[2])
    t.truthy(stopped['2'])
    t.eq(opened.refreshed, 1, 'the list is refreshed while agents are left')
    opts.confirm(opened, items[1])
    t.eq(focused, { '1' })
    t.truthy(opened.closed)
    local again = picker.open(snacks, host)
    again.opts.actions.agents_toolkit_stop(again, again.opts.finder()[1])
    t.truthy(again.closed, 'the picker closes with the last agent')
  end)

  t.it('maps its keys under <leader>aT, clear of LazyVim\'s AI extras, and names the group for which-key', function()
    local taken = { 'a', 'b', 'C', 'c', 'd', 'e', 'f', 'h', 'm', 'n', 'p', 'q', 'r', 's', 't', 'v', 'x' }
    t.eq(keys.GROUP, '<leader>aT')
    t.falsy(vim.tbl_contains(taken, keys.GROUP:sub(-1)), 'the second key is free')
    local added, ran = nil, {}
    with({}, { ['which-key'] = { add = function(spec) added = spec end } }, function()
      local remove = keys.install({
        toggle = function() ran[#ran + 1] = 'toggle' end,
        pick = function() ran[#ran + 1] = 'pick' end,
        log = function() ran[#ran + 1] = 'log' end,
      })
      t.eq(vim.fn.maparg('<leader>aTp', 'n', false, true).desc, 'Pick an agent')
      vim.fn.maparg('<leader>aTt', 'n', false, true).callback()
      t.eq(ran, { 'toggle' })
      t.eq(added[2], { '<leader>aT', group = 'agents toolkit' })
      remove()
      t.eq(vim.fn.maparg('<leader>aTp', 'n'), '')
    end)
  end)

  t.it('shows the number of agents in lualine, nothing without agents', function()
    t.eq(lualine.text(0), '')
    t.eq(lualine.text(2), lualine.ICON .. ' 2')
    local count = 0
    local component = lualine.component(function() return count end)
    t.falsy(component.cond())
    count = 3
    t.truthy(component.cond())
    t.eq(component[1](), lualine.ICON .. ' 3')
  end)

  t.it('adds its component to the front of LazyVim\'s lualine_x once, also when lualine loads later', function()
    local config = { sections = { lualine_x = { 'encoding' } } }
    local setups = 0
    local fake = {
      get_config = function() return vim.deepcopy(config) end,
      setup = function(next_config) config, setups = next_config, setups + 1 end,
    }
    local group = vim.api.nvim_create_augroup('agents_toolkit_lualine_test', { clear = true })
    with({}, { lualine = false }, function()
      package.loaded.lualine = nil
      lualine.install(function() return 1 end, group)
      t.eq(setups, 0, 'lualine is not loaded yet')
      package.loaded.lualine = fake
      vim.api.nvim_exec_autocmds('User', { pattern = 'LazyLoad', data = 'lualine.nvim' })
      t.wait_for(function() return setups == 1 end, 2000, 'lualine set up again')
      t.truthy(config.sections.lualine_x[1].agents_toolkit)
      t.eq(config.sections.lualine_x[2], 'encoding')
      t.truthy(lualine.add(function() return 1 end))
      t.eq(setups, 1, 'not added twice')
      lualine.remove()
      t.eq(config.sections.lualine_x, { 'encoding' }, 'taken out again')
    end)
    vim.api.nvim_del_augroup_by_id(group)
  end)
end)
