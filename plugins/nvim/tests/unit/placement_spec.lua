local t = require('harness')
local placement = require('agents_toolkit.core.placement')

t.describe('placement', function()
  t.it('defaults to the bottom panel, 0.4 high', function()
    local place, problems = placement.normalize({})
    t.eq(place, { position = 'bottom', size = 0.4 })
    t.eq(problems, {})
    t.eq(placement.snacks_window(place), { position = 'bottom', height = 0.4, stack = true })
  end)

  t.it('takes Snacks\' positions and a size in lines, columns or as a fraction', function()
    t.eq(placement.normalize({ position = 'right', size = 50 }), { position = 'right', size = 50 })
    t.eq(placement.snacks_window({ position = 'right', size = 50 }), { position = 'right', width = 50, stack = true })
    t.eq(placement.snacks_window({ position = 'top', size = 12 }), { position = 'top', height = 12, stack = true })
    t.eq(placement.snacks_window({ position = 'left', size = 0.3 }), { position = 'left', width = 0.3, stack = true })
  end)

  t.it('replaces a wrong position or size by its default and says why', function()
    local place, problems = placement.normalize({ position = 'tab', size = 1.5 })
    t.eq(place, { position = 'bottom', size = 0.4 })
    t.eq(#problems, 2)
    t.contains(problems[1], 'position "tab"')
    t.contains(problems[2], 'size 1.5')
    t.eq(#select(2, placement.normalize({ size = 0 })), 1)
    t.eq(#select(2, placement.normalize({ size = '10' })), 1)
  end)

  t.it('chooses the current tab page, else the first with the folder as its own (root or :tcd), else the current', function()
    local function matches(folder) return folder == '/site' end
    local tabs = {
      { id = 1, folders = { '/site' }, own = {} },
      { id = 2, folders = { '/other' }, own = { '/other' } },
      { id = 3, folders = { '/x', '/site' }, own = { '/site' } },
      { id = 4, folders = { '/site' }, own = { '/site' } },
    }
    t.eq(placement.choose_tab(tabs, 1, matches), 1, 'the current one matches (through the global folder)')
    t.eq(placement.choose_tab(tabs, 4, matches), 4, 'the current one matches')
    t.eq(placement.choose_tab(tabs, 2, matches), 3, 'the first whose project root matches')
    local only_global = { { id = 1, folders = { '/site' }, own = {} }, { id = 2, folders = { '/other' }, own = {} } }
    t.eq(placement.choose_tab(only_global, 2, matches), 2, 'only the global folder matches: the current one')
  end)
end)
