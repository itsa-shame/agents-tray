-- The launches this Neovim runs: launch id -> its terminal, while the terminal is open. Each change makes a new map.
local M = {}

function M.new()
  local entries = {}
  local order = {}
  local registry = {}

  function registry.add(id, terminal)
    entries = vim.tbl_extend('force', entries, { [id] = terminal })
    order = vim.list_extend(vim.tbl_filter(function(known)
      return known ~= id
    end, order), { id })
  end

  function registry.terminal_of(id)
    return entries[id]
  end

  function registry.knows(id)
    return entries[id] ~= nil
  end

  --- Forgets a terminal that closed; returns the ids of the launches it ran (normally one).
  function registry.remove(terminal)
    local gone = vim.tbl_filter(function(id)
      return entries[id] == terminal
    end, order)
    if #gone == 0 then
      return gone
    end
    local kept = vim.tbl_filter(function(id)
      return entries[id] ~= terminal
    end, order)
    local next_entries = {}
    for _, id in ipairs(kept) do
      next_entries[id] = entries[id]
    end
    entries, order = next_entries, kept
    return gone
  end

  --- The ids of the launches whose terminals are open, oldest first: `ide.attach` `launches`.
  function registry.ids()
    return vim.list_slice(order, 1)
  end

  return registry
end

return M
