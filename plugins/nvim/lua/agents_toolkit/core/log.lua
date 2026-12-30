-- The plugin's log: the last entries in memory, for :AgentsToolkitLog and :checkhealth. It never shows anything itself;
-- what the user must see goes through vim.notify from the helper, sparingly.
local M = {}

--- A new log keeping the last `limit` entries; `now()` gives the time text of an entry.
function M.new(limit, now)
  local entries = {}
  local clock = now or function()
    return os.date('%Y-%m-%d %H:%M:%S')
  end

  local function add(level, text)
    local next_entries = #entries >= limit and vim.list_slice(entries, #entries - limit + 2) or vim.list_slice(entries, 1)
    next_entries[#next_entries + 1] = { time = clock(), level = level, message = text }
    entries = next_entries
  end

  return {
    info = function(text)
      add('INFO', text)
    end,
    warn = function(text)
      add('WARN', text)
    end,
    error = function(text)
      add('ERROR', text)
    end,
    --- The entries, oldest first.
    entries = function()
      return vim.list_slice(entries, 1)
    end,
    --- The entries as lines of text.
    lines = function()
      return vim.tbl_map(function(entry)
        return string.format('%s %-5s %s', entry.time, entry.level, entry.message)
      end, entries)
    end,
  }
end

return M
