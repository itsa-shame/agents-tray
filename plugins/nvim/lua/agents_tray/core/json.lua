-- JSON as read from the channel: vim.json with null as vim.NIL, and checks for the shapes a message may take.
local M = {}

--- JSON null as decoded and as it must be encoded (`"id": null`).
M.null = vim.NIL

--- The text decoded, or nil and the reason when it is not JSON.
function M.decode(text)
  local ok, value = pcall(vim.json.decode, text)
  if not ok then
    return nil, tostring(value)
  end
  return value
end

--- The value as one line of JSON.
function M.encode(value)
  return vim.json.encode(value)
end

--- Whether a decoded value is a JSON object (a table that is not a list; `{}` decodes to an empty dict).
function M.is_object(value)
  if type(value) ~= 'table' then
    return false
  end
  if next(value) == nil then
    return getmetatable(value) ~= nil -- vim.json gives `{}` a metatable and `[]` none
  end
  return not vim.islist(value)
end

--- Whether a decoded value is a JSON array.
function M.is_array(value)
  return type(value) == 'table' and vim.islist(value) and (next(value) ~= nil or getmetatable(value) == nil)
end

--- A field that is a non-empty string, else nil.
function M.non_empty_string(fields, name)
  local value = fields[name]
  return (type(value) == 'string' and value ~= '') and value or nil
end

--- A field that is a non-empty array of strings, else nil.
function M.string_list(fields, name)
  local value = fields[name]
  if not M.is_array(value) or #value == 0 then
    return nil
  end
  for _, part in ipairs(value) do
    if type(part) ~= 'string' then
      return nil
    end
  end
  return value
end

--- A field that is missing or null.
function M.is_absent(fields, name)
  return fields[name] == nil or fields[name] == M.null
end

return M
