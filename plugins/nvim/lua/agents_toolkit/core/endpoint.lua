-- Where the backend listens: the Windows named pipe `\\.\pipe\AgentsToolkit-<hex>` or the Unix socket
-- `<data>/backend/backend.sock` (the backend's NamedPipeTransport.NameFor and BackendProtocol.SocketName).
local constants = require('agents_toolkit.core.constants')
local paths = require('agents_toolkit.core.paths')

local M = {}

--- Characters whose upper case .NET's ToUpperInvariant keeps although Neovim's case table maps them:
--- `ß` (U+00DF; Neovim gives `ẞ`, U+1E9E) and the dotless `ı` (U+0131; Neovim gives `I`).
local KEEP_CASE = {
  ['\195\159'] = true,
  ['\196\177'] = true,
}

--- Upper-cases as .NET's string.ToUpperInvariant does: one character at a time, each to one character. ASCII by hand
--- (whatever 'casemap' says), every other character with Neovim's case table (vim.fn.toupper), except the two above;
--- a character whose upper case would be more than one character stays as it is. Bytes that are not UTF-8 stay.
function M.upper_invariant(text)
  return (text:gsub('[%z\1-\127\194-\244][\128-\191]*', function(char)
    if #char == 1 then
      local byte = char:byte()
      return (byte >= 97 and byte <= 122) and string.char(byte - 32) or char
    end
    if KEEP_CASE[char] then
      return char
    end
    local upper = vim.fn.toupper(char)
    return vim.fn.strchars(upper) == 1 and upper or char
  end))
end

--- The Windows pipe name of the backend's instance folder: `AgentsToolkit-` and the first 8 bytes, lower-case hex, of the
--- SHA-256 of the folder's full path (UTF-8, no trailing separator, upper-cased). `cwd` resolves a relative folder.
function M.pipe_name(instance_folder, cwd)
  local full = paths.full(instance_folder, 'windows', cwd)
  local hash = vim.fn.sha256(M.upper_invariant(full))
  local old = constants.OLD_DATA_FOLDER_NAME
  local in_old = M.upper_invariant(full):match('([^\\]+)\\[^\\]+$') == old:upper()
  return (in_old and old .. '-' or constants.PIPE_NAME_PREFIX) .. hash:sub(1, constants.PIPE_HASH_HEX_DIGITS):lower()
end

--- The backend's channel for its instance folder on `os`.
function M.for_folder(instance_folder, os, cwd)
  if os == 'windows' then
    return constants.PIPE_FOLDER .. M.pipe_name(instance_folder, cwd)
  end
  return paths.join(os, instance_folder, constants.BACKEND_SOCKET_NAME)
end

return M
