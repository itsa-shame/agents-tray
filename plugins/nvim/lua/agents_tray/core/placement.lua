-- Where an agent's terminal goes: the rules as plain functions (host/dock.lua does the windows).
--   position = 'bottom' (default): a dock across the whole width at the bottom of the folder's tab page, like an
--              IDE's terminal panel; a second agent goes beside the first in it;
--              'right': a dock across the whole height at the right; a second agent goes below the first;
--              'tab': a tab page of its own.
--   size     = a fraction of the editor (0 < size < 1; default 0.4, as LazyVim's terminal) or a number of lines
--              (bottom) or columns (right).
local M = {}

M.POSITIONS = { bottom = true, right = true, tab = true }
M.DEFAULT_POSITION = 'bottom'
M.DEFAULT_SIZE = 0.4

--- The smallest dock, whatever the size says.
M.MIN_LINES = 10
M.MIN_COLUMNS = 40

--- What a dock always leaves of the editor: lines above a bottom dock, columns left of a right dock.
M.KEEP_LINES = 3
M.KEEP_COLUMNS = 20

--- Lines the editor uses besides windows' text: the tab line and a status line (the command line comes on top).
local CHROME_LINES = 2

local function valid_size(size)
  return type(size) == 'number' and size > 0 and (size < 1 or size % 1 == 0)
end

--- The placement of setup()'s options: { position, size }, and the problems found (each replaced by its default).
function M.normalize(options)
  local problems = {}
  local position, size = options.position, options.size
  if position == nil then
    position = M.DEFAULT_POSITION
  elseif not M.POSITIONS[position] then
    problems[#problems + 1] = string.format('position %s is not "bottom", "right" or "tab"', vim.inspect(position))
    position = M.DEFAULT_POSITION
  end
  if size == nil then
    size = M.DEFAULT_SIZE
  elseif not valid_size(size) then
    problems[#problems + 1] = string.format('size %s is neither a fraction (0 to 1) nor a whole number', vim.inspect(size))
    size = M.DEFAULT_SIZE
  end
  return { position = position, size = size }, problems
end

local function clamp(value, low, high)
  return math.max(low, math.min(value, high))
end

--- The dock's height (bottom) or width (right) for an editor of { lines, columns, cmdheight }.
function M.dock_length(place, editor)
  local total, minimum, keep
  if place.position == 'right' then
    total, minimum, keep = editor.columns, M.MIN_COLUMNS, M.KEEP_COLUMNS
  else
    total, minimum, keep = editor.lines - editor.cmdheight - CHROME_LINES, M.MIN_LINES, M.KEEP_LINES
  end
  local wanted = place.size < 1 and math.floor(total * place.size) or place.size
  return clamp(math.max(wanted, minimum), 1, math.max(1, total - keep))
end

--- The tab page an agent's terminal goes to. `tabs` = list of { id, cwd, has_local } (has_local: the tab page has a
--- working folder of its own, :tcd); `matches(cwd)` says whether a folder is the launch's. The current tab page when
--- its folder matches, else the first tab page whose own folder matches, else (only the global folder matches) the
--- current one.
function M.choose_tab(tabs, current, matches)
  for _, tab in ipairs(tabs) do
    if tab.id == current and matches(tab.cwd) then
      return current
    end
  end
  for _, tab in ipairs(tabs) do
    if tab.has_local and matches(tab.cwd) then
      return tab.id
    end
  end
  return current
end

return M
