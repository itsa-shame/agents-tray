-- The agent terminals' windows in a real Neovim, with fake jobs (no process starts): the bottom dock, a second agent
-- beside the first, the folder's tab page, a hidden agent shown again, the end of a process, the right dock, the
-- 'tab' position. Headless Neovim's editor is 24 lines by 80 columns: a bottom dock is 10 lines (0.4 of 21 is 8, the
-- minimum is 10), a right one 40 columns.
local t = require('harness')
local fakes = require('fakes')
local paths = require('agents_tray.core.paths')
local terminal = require('agents_tray.host.terminal')

local os = paths.current_os()
local base, place, jobs, stopped, host, closed, group

local LAUNCHES = {
  '0123456789abcdef0123456789abcdef',
  'fedcba9876543210fedcba9876543210',
}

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
  return host.open({
    launch = LAUNCHES[index],
    folder = in_folder or base,
    title = title or 'Claude',
    command = { '/opt/tray/agents-tray-cli', 'run' },
  })
end

--- The fake process of a terminal ends.
local function exit(agent)
  for _, job in ipairs(jobs) do
    if job.id == agent.job then
      job.on_exit(job.id, 0)
    end
  end
  t.wait_for(function() return not vim.api.nvim_buf_is_valid(agent.buf) end, 2000, 'the buffer to go')
end

local function window_of(agent)
  return vim.fn.win_findbuf(agent.buf)[1]
end

local function position(win)
  return vim.api.nvim_win_get_position(win)
end

local function tab_windows()
  return vim.tbl_filter(function(win)
    return vim.api.nvim_win_get_config(win).relative == ''
  end, vim.api.nvim_tabpage_list_wins(0))
end

t.describe('dock', function()
  t.before_each(function()
    base = base or paths.full(vim.fn.tempname(), os)
    vim.fn.mkdir(base, 'p')
    base = vim.uv.fs_realpath(base) or base -- macOS's temporary folder is behind a link (/var -> /private/var)
    reset()
    place, jobs, stopped, closed = require('agents_tray.core.placement').normalize({}), {}, {}, {}
    group = vim.api.nvim_create_augroup('agents_tray_dock_test', { clear = true })
    host = terminal.new({
      os = os,
      logger = fakes.logger(),
      augroup = group,
      placement = function() return place end,
      start_job = function(command, cwd, on_exit)
        local job = { id = 900000 + #jobs + 1, command = command, cwd = cwd, on_exit = on_exit }
        jobs[#jobs + 1] = job
        return job.id
      end,
      stop_job = function(job) stopped[#stopped + 1] = job end,
    })
    host.on_closed(function(agent) closed[#closed + 1] = agent.launch end)
  end)
  t.after_each(function()
    host.close_all()
    vim.api.nvim_del_augroup_by_id(group)
    reset()
  end)

  t.it('opens a dock across the bottom of the current tab page and focuses it', function()
    local above = vim.api.nvim_get_current_win()
    local agent = open(1)
    local win = window_of(agent)
    t.eq(#vim.api.nvim_list_tabpages(), 1, 'no new tab page')
    t.eq(#tab_windows(), 2)
    t.eq(vim.api.nvim_get_current_win(), win, 'the dock has the focus')
    t.truthy(position(win)[1] > position(above)[1], 'below the window that was there')
    t.eq(position(win)[2], 0)
    t.eq(vim.api.nvim_win_get_width(win), vim.o.columns, 'across the whole width')
    t.eq(vim.api.nvim_win_get_height(win), 10)
    t.truthy(vim.wo[win].winfixheight)
    t.eq(vim.w[win].agents_tray_dock, 'bottom')
    t.eq(vim.api.nvim_buf_get_name(agent.buf), 'agents-tray://Claude')
    t.falsy(vim.bo[agent.buf].buflisted)
    t.eq(jobs[1].cwd, base)
  end)

  t.it('puts a second agent beside the first in the dock', function()
    local first = open(1)
    local second = open(2, nil, 'Codex')
    local a, b = window_of(first), window_of(second)
    t.eq(#vim.api.nvim_list_tabpages(), 1)
    t.eq(#tab_windows(), 3, 'no second full-width split')
    t.eq(position(a)[1], position(b)[1], 'on the same row')
    t.truthy(position(b)[2] > position(a)[2], 'side by side')
    t.eq(vim.api.nvim_win_get_height(b), 10)
    t.truthy(vim.wo[b].winfixheight)
    t.eq(vim.api.nvim_win_get_width(a) + vim.api.nvim_win_get_width(b) + 1, vim.o.columns)
    t.eq(vim.api.nvim_get_current_win(), b)
  end)

  t.it('opens in the tab page whose folder is the launch\'s: the current one first', function()
    local a, b = folder('a'), folder('b')
    vim.cmd('tabnew | tcd ' .. vim.fn.fnameescape(a))
    local tab_a = vim.api.nvim_get_current_tabpage()
    vim.cmd('tabnew | tcd ' .. vim.fn.fnameescape(b))
    local tab_b = vim.api.nvim_get_current_tabpage()
    local in_a = open(1, a)
    t.eq(vim.api.nvim_win_get_tabpage(window_of(in_a)), tab_a)
    t.eq(vim.api.nvim_get_current_tabpage(), tab_a)
    local in_b = open(2, b)
    t.eq(vim.api.nvim_win_get_tabpage(window_of(in_b)), tab_b)
    t.eq(#vim.api.nvim_list_tabpages(), 3)
  end)

  t.it('opens in the current tab page when only the global folder matches, in the folder', function()
    vim.cmd('tabnew | tcd ' .. vim.fn.fnameescape(folder('elsewhere')))
    local current = vim.api.nvim_get_current_tabpage()
    local agent = open(1, base)
    local win = window_of(agent)
    t.eq(vim.api.nvim_win_get_tabpage(win), current)
    t.truthy(paths.same(vim.fn.getcwd(win), base, os), 'the dock window works in the launch\'s folder')
  end)

  t.it('shows a hidden agent again in the dock of its folder\'s tab page, beside another agent', function()
    local first, second = open(1), open(2)
    vim.api.nvim_win_close(window_of(first), true)
    vim.cmd('wincmd t')
    t.eq(window_of(first), nil)
    t.truthy(host.focus(first))
    local a, b = window_of(first), window_of(second)
    t.eq(vim.api.nvim_get_current_win(), a)
    t.eq(position(a)[1], position(b)[1], 'back in the dock row')
    t.truthy(vim.wo[a].winfixheight)
    vim.api.nvim_win_close(b, true)
    vim.api.nvim_win_close(a, true)
    t.truthy(host.focus(second))
    t.eq(vim.api.nvim_win_get_height(window_of(second)), 10, 'a new dock when none is left')
    t.eq(position(window_of(second))[2], 0)
  end)

  t.it('goes to an agent\'s window that is still shown', function()
    local agent = open(1)
    vim.cmd('wincmd t')
    t.truthy(host.focus(agent))
    t.eq(vim.api.nvim_get_current_win(), window_of(agent))
    t.eq(#tab_windows(), 2, 'no new window')
  end)

  t.it('closes only the dock window when the process ends', function()
    vim.cmd('vsplit')
    local left, right = unpack(tab_windows())
    local agent = open(1)
    t.eq(#tab_windows(), 3)
    exit(agent)
    t.eq(#tab_windows(), 2)
    t.truthy(vim.api.nvim_win_is_valid(left) and vim.api.nvim_win_is_valid(right), 'the other windows stay')
    t.eq(#vim.api.nvim_list_tabpages(), 1)
    t.eq(closed, { LAUNCHES[1] })
  end)

  t.it('leaves an empty buffer when the dock window was the last window of its tab page', function()
    vim.cmd('tabnew | tcd ' .. vim.fn.fnameescape(folder('alone')))
    local agent = open(1, folder('alone'))
    local win = window_of(agent)
    vim.api.nvim_set_current_win(win)
    vim.cmd('only')
    exit(agent)
    t.eq(#vim.api.nvim_list_tabpages(), 2, 'the tab page stays')
    t.truthy(vim.api.nvim_win_is_valid(win))
    local buf = vim.api.nvim_win_get_buf(win)
    t.eq(vim.api.nvim_buf_get_name(buf), '')
    t.eq(vim.api.nvim_buf_get_lines(buf, 0, -1, false), { '' })
    t.eq(vim.w[win].agents_tray_dock, nil)
    t.falsy(vim.wo[win].winfixheight)
  end)

  t.it('closes the dock window and wipes the buffer on close (the wipe ends a terminal\'s job)', function()
    local agent = open(1)
    host.close(agent)
    t.eq(stopped, {}, 'no jobstop for a job that does not run any more')
    t.falsy(vim.api.nvim_buf_is_valid(agent.buf))
    t.eq(#tab_windows(), 1)
    t.eq(closed, { LAUNCHES[1] })
  end)

  t.it('docks at the right when asked, a second agent below the first', function()
    place = { position = 'right', size = 1 / 3 }
    local first = open(1)
    local second = open(2)
    local a, b = window_of(first), window_of(second)
    t.eq(#tab_windows(), 3)
    t.eq(vim.api.nvim_win_get_width(a), 40)
    t.eq(position(a)[2], vim.o.columns - 40)
    t.truthy(vim.wo[a].winfixwidth)
    t.eq(position(b)[2], position(a)[2], 'in the same column')
    t.truthy(position(b)[1] > position(a)[1], 'below')
  end)

  t.it('takes the dock\'s size in lines', function()
    place = { position = 'bottom', size = 12 }
    t.eq(vim.api.nvim_win_get_height(window_of(open(1))), 12)
  end)

  t.it('opens a tab page of its own with the tab position, and closes it at the end', function()
    place = { position = 'tab', size = 1 / 3 }
    local a = folder('own')
    local agent = open(1, a)
    t.eq(#vim.api.nvim_list_tabpages(), 2)
    t.truthy(paths.same(vim.fn.getcwd(-1, vim.fn.tabpagenr()), a, os))
    exit(agent)
    t.eq(#vim.api.nvim_list_tabpages(), 1)
  end)

  t.it('leaves no window and no buffer behind when the job does not start', function()
    host = terminal.new({
      os = os, logger = fakes.logger(), augroup = group,
      placement = function() return place end,
      start_job = function() return -1 end,
    })
    local windows, buffers = #tab_windows(), #vim.api.nvim_list_bufs()
    t.raises(function() open(1) end, 'is not executable')
    t.eq(#tab_windows(), windows)
    t.eq(#vim.api.nvim_list_bufs(), buffers)
  end)
end)
