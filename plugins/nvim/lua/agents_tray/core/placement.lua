-- Where an agent's terminal goes: the rules as plain functions. Agents open as Snacks terminals (host/terminal.lua):
--   position = Snacks' window position: 'bottom' (default; the panel LazyVim's <C-/> terminal uses, a second agent
--              beside the first), 'top', 'left', 'right' or 'float';
--   size     = a fraction of the editor (0 < size < 1; default 0.4, as LazyVim's terminal) or a number of lines
--              (bottom, top) or columns (left, right).
local M = {}

M.POSITIONS = { bottom = true, top = true, left = true, right = true, float = true }
M.DEFAULT_POSITION = 'bottom'
M.DEFAULT_SIZE = 0.4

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
    problems[#problems + 1] = string.format('position %s is not "bottom", "top", "left", "right" or "float"',
      vim.inspect(position))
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

--- Snacks' window options for a placement: the position, the size as height and/or width, stacked with the other
--- terminals of that position (a second bottom agent sits beside the first, as LazyVim's terminals do).
function M.snacks_window(place)
  local window = { position = place.position, stack = true }
  if place.position == 'left' or place.position == 'right' then
    window.width = place.size
  elseif place.position == 'float' then
    window.width, window.height = place.size, place.size
  else
    window.height = place.size
  end
  return window
end

--- The tab page an agent's terminal goes to. `tabs` = list of { id, folders, own }: `folders` are the tab page's
--- working folder and project root (LazyVim.root() of its current window), `own` those that belong to the tab page
--- itself (the root, and the working folder when set with :tcd); `matches(folder)` says whether a folder is the
--- launch's. The current tab page when one of its folders matches, else the first tab page with a matching folder of
--- its own, else (only the global working folder matches) the current one.
function M.choose_tab(tabs, current, matches)
  local function any(folders)
    for _, folder in ipairs(folders) do
      if matches(folder) then
        return true
      end
    end
    return false
  end
  for _, tab in ipairs(tabs) do
    if tab.id == current and any(tab.folders) then
      return current
    end
  end
  for _, tab in ipairs(tabs) do
    if any(tab.own) then
      return tab.id
    end
  end
  return current
end

return M
