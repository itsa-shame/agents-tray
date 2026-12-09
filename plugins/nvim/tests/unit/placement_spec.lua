local t = require('harness')
local placement = require('agents_tray.core.placement')

local EDITOR = { lines = 60, columns = 200, cmdheight = 1 }

t.describe('placement', function()
  t.it('defaults to a bottom dock of 0.4', function()
    local place, problems = placement.normalize({})
    t.eq(place, { position = 'bottom', size = 0.4 })
    t.eq(problems, {})
  end)

  t.it('takes a position and a size in lines or as a fraction', function()
    t.eq(placement.normalize({ position = 'right', size = 50 }), { position = 'right', size = 50 })
    t.eq(placement.normalize({ position = 'tab', size = 0.25 }), { position = 'tab', size = 0.25 })
  end)

  t.it('replaces a wrong position or size by its default and says why', function()
    local place, problems = placement.normalize({ position = 'left', size = 1.5 })
    t.eq(place, { position = 'bottom', size = 0.4 })
    t.eq(#problems, 2)
    t.contains(problems[1], 'position "left"')
    t.contains(problems[2], 'size 1.5')
    t.eq(#select(2, placement.normalize({ size = 0 })), 1)
    t.eq(#select(2, placement.normalize({ size = '10' })), 1)
  end)

  t.it('makes a bottom dock 0.4 of the editor\'s height by default, at least 10 lines', function()
    local default = placement.normalize({})
    t.eq(placement.dock_length(default, EDITOR), 22) -- (60 - 1 - 2) * 0.4
    t.eq(placement.dock_length(default, { lines = 40, columns = 120, cmdheight = 1 }), 14)
    t.eq(placement.dock_length(default, { lines = 24, columns = 80, cmdheight = 1 }), 10, 'at least 10 lines')
    t.eq(placement.dock_length({ position = 'bottom', size = 1 / 3 }, EDITOR), 19)
    t.eq(placement.dock_length({ position = 'bottom', size = 15 }, EDITOR), 15)
    t.eq(placement.dock_length({ position = 'bottom', size = 0.9 }, EDITOR), 51)
    t.eq(placement.dock_length({ position = 'bottom', size = 500 }, EDITOR), 54, 'leaves 3 lines')
    t.eq(placement.dock_length({ position = 'bottom', size = 1 / 3 }, { lines = 8, columns = 80, cmdheight = 1 }), 2)
  end)

  t.it('makes a right dock a third of the editor\'s width, at least 40 columns', function()
    t.eq(placement.dock_length({ position = 'right', size = 1 / 3 }, EDITOR), 66)
    t.eq(placement.dock_length({ position = 'right', size = 1 / 3 }, { lines = 24, columns = 80, cmdheight = 1 }), 40)
    t.eq(placement.dock_length({ position = 'right', size = 300 }, EDITOR), 180, 'leaves 20 columns')
  end)

  t.it('chooses the current tab page, else the first with the folder of its own, else the current one', function()
    local function matches(cwd) return cwd == '/site' end
    local tabs = {
      { id = 1, cwd = '/site', has_local = false },
      { id = 2, cwd = '/other', has_local = true },
      { id = 3, cwd = '/site', has_local = true },
      { id = 4, cwd = '/site', has_local = true },
    }
    t.eq(placement.choose_tab(tabs, 1, matches), 1, 'the current one matches (through the global folder)')
    t.eq(placement.choose_tab(tabs, 4, matches), 4, 'the current one matches')
    t.eq(placement.choose_tab(tabs, 2, matches), 3, 'the first with the folder of its own')
    local only_global = { { id = 1, cwd = '/site', has_local = false }, { id = 2, cwd = '/other', has_local = true } }
    t.eq(placement.choose_tab(only_global, 2, matches), 2, 'only the global folder matches: the current one')
  end)
end)
