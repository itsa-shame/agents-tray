-- Path rules of each OS as plain string functions, so the rules of every OS can be tested on any host.
-- `os` is 'windows', 'macos' or 'linux' (every other Unix follows 'linux').
local M = {}

--- The OS this Neovim runs on.
function M.current_os()
  if vim.fn.has('win32') == 1 then
    return 'windows'
  end
  if vim.fn.has('mac') == 1 or vim.uv.os_uname().sysname == 'Darwin' then
    return 'macos'
  end
  return 'linux'
end

local this_os = M.current_os()

local function is_windows(os)
  return os == 'windows'
end

--- Windows and macOS file systems ignore case (by default).
function M.ignores_case(os)
  return os == 'windows' or os == 'macos'
end

--- Whether a path is absolute: `X:\` or `X:/` or a UNC path `\\server\share` on Windows (a fully qualified path, as
--- .NET's Path.IsPathFullyQualified), `/...` elsewhere.
function M.is_absolute(path, os)
  if type(path) ~= 'string' or path == '' then
    return false
  end
  if is_windows(os) then
    return path:match('^%a:[\\/]') ~= nil or path:match('^[\\/][\\/][^\\/]') ~= nil
  end
  return path:sub(1, 1) == '/'
end

--- The last part of a path (`agents-toolkit-cli.exe` of `C:\x\agents-toolkit-cli.exe`); `\` separates too on Windows.
function M.basename(path, os)
  local pattern = is_windows(os) and '[^\\/]*$' or '[^/]*$'
  return path:match(pattern) or ''
end

--- Splits a Windows path into its root (`C:\`, `\\server\share\`, `\`, or '' for a relative path) and the rest.
local function windows_root(path)
  local unc_server, unc_share, unc_rest = path:match('^\\\\([^\\]+)\\([^\\]+)(.*)$')
  if unc_server ~= nil then
    return '\\\\' .. unc_server .. '\\' .. unc_share .. '\\', unc_rest
  end
  local drive, rest = path:match('^(%a:)(.*)$')
  if drive ~= nil then
    return drive .. '\\', rest
  end
  if path:sub(1, 1) == '\\' then
    return '\\', path
  end
  return '', path
end

--- Resolves `.` and `..` and drops empty parts; `..` never climbs above the root.
local function resolve_parts(text, separator)
  local parts = {}
  for part in text:gmatch('[^' .. (separator == '\\' and '\\\\' or '/') .. ']+') do
    if part == '..' then
      parts = vim.list_slice(parts, 1, #parts - 1)
    elseif part ~= '.' then
      parts = vim.list_extend(vim.list_slice(parts, 1), { part })
    end
  end
  return table.concat(parts, separator)
end

--- A Windows path made full (as .NET's Path.GetFullPath, for the cases a data folder can take): `/` becomes `\`,
--- repeated separators, `.` and `..` are resolved, a relative path is taken from `cwd`, a drive's root keeps its
--- separator and nothing else ends in one.
local function windows_full(path, cwd)
  local text = path:gsub('/', '\\')
  local root, rest = windows_root(text)
  if root == '' then
    return windows_full((cwd or 'C:\\') .. '\\' .. text, nil)
  end
  if root == '\\' and cwd ~= nil then
    local cwd_root = windows_root((cwd:gsub('/', '\\')))
    root = cwd_root ~= '' and cwd_root ~= '\\' and cwd_root or root
  end
  return root .. resolve_parts(rest, '\\')
end

--- A POSIX path made full: a relative one is taken from `cwd`, `//`, `.` and `..` are resolved, no trailing `/`.
local function posix_full(path, cwd)
  if path:sub(1, 1) ~= '/' then
    return posix_full((cwd or '/') .. '/' .. path, nil)
  end
  return '/' .. resolve_parts(path, '/')
end

--- The full path of `path` on `os`, relative paths taken from `cwd` (Neovim's own working folder by default).
function M.full(path, os, cwd)
  local base = cwd or vim.uv.cwd()
  if is_windows(os) then
    return windows_full(path, base)
  end
  return posix_full(path, base)
end

--- Joins parts with the OS's separator and resolves the result as Node's path.join does (a relative path stays
--- relative): used for the data folder and the socket path, which must be spelled as the other helpers spell them.
function M.join(os, ...)
  local separator = is_windows(os) and '\\' or '/'
  local text = table.concat({ ... }, separator)
  if is_windows(os) then
    text = text:gsub('/', '\\')
    local root, rest = windows_root(text)
    return root .. resolve_parts(rest, '\\')
  end
  local absolute = text:sub(1, 1) == '/'
  local joined = resolve_parts(text, '/')
  return (absolute and '/' or '') .. joined
end

--- Lower-cases a path for comparing: ASCII by hand, other characters with Neovim's own case table.
function M.lower(text)
  return (text:gsub('[%z\1-\127\194-\244][\128-\191]*', function(char)
    if #char == 1 then
      local byte = char:byte()
      return (byte >= 65 and byte <= 90) and string.char(byte + 32) or char
    end
    return vim.fn.tolower(char)
  end))
end

--- A path on this machine with its links resolved when it exists, else as given: macOS's /var and /tmp lead to
--- /private/..., and Neovim's working folder is the resolved one while the tray names a folder as it was picked.
local function real(path, os)
  if os ~= this_os then
    return path
  end
  return vim.uv.fs_realpath(path) or path
end

local function comparable(path, os, cwd)
  local full = real(M.full(path, os, cwd), os)
  return M.ignores_case(os) and M.lower(full) or full
end

--- Whether two paths name one folder: made full, trailing separators aside, case aside on Windows and macOS, links
--- resolved for a folder on this machine.
function M.same(a, b, os, cwd)
  return comparable(a, os, cwd) == comparable(b, os, cwd)
end

--- Whether `folder` is one of `folders`.
function M.contains(folders, folder, os, cwd)
  for _, owned in ipairs(folders) do
    if M.same(owned, folder, os, cwd) then
      return true
    end
  end
  return false
end

return M
