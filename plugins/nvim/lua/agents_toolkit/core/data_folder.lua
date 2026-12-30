-- The tray's data folder and the backend's instance folder in it: the same rules as the VS Code extension
-- (plugins/vscode/src/core/dataFolder.ts) and the backend's AppPaths.
local constants = require('agents_toolkit.core.constants')
local paths = require('agents_toolkit.core.paths')

local M = {}

--- The tray's data folder.
--- `source` = { getenv = function(name): string|nil, os = 'windows'|'macos'|'linux', home = string,
--- exists = function(folder): boolean (an older version's folder is used while there is no new one) }.
--- AGENTS_TOOLKIT_DATA when set (and not empty), else `%LOCALAPPDATA%\AgentsToolkit` (Windows; the profile's AppData\Local
--- without LOCALAPPDATA), `~/Library/Application Support/AgentsToolkit` (macOS), `$XDG_DATA_HOME/AgentsToolkit` when that is
--- absolute, else `~/.local/share/AgentsToolkit` (Linux and the rest).
function M.data_folder(source)
  local getenv, os, home = source.getenv, source.os, source.home
  local override = getenv(constants.DATA_FOLDER_ENV)
  if override ~= nil and override ~= '' then
    return override
  end

  local function in_place(place)
    local folder = paths.join(os, place, constants.DATA_FOLDER_NAME)
    local old = paths.join(os, place, constants.OLD_DATA_FOLDER_NAME)
    local exists = source.exists or function() return false end
    return (not exists(folder) and exists(old)) and old or folder
  end

  if os == 'windows' then
    local local_app_data = getenv('LOCALAPPDATA')
    local base = (local_app_data ~= nil and local_app_data ~= '') and local_app_data
      or paths.join(os, home, 'AppData', 'Local')
    return in_place(base)
  end
  if os == 'macos' then
    return in_place(paths.join(os, home, 'Library', 'Application Support'))
  end

  local xdg = getenv('XDG_DATA_HOME')
  local base = (xdg ~= nil and paths.is_absolute(xdg, os)) and xdg or paths.join(os, home, '.local', 'share')
  return in_place(base)
end

--- `<data>/backend`: the backend's instance folder, which names its channel.
function M.backend_folder(data, os)
  return paths.join(os, data, constants.BACKEND_FOLDER_NAME)
end

--- The data folder of this Neovim's environment.
function M.current(os)
  return M.data_folder({
    getenv = function(name)
      return vim.env[name]
    end,
    os = os,
    home = vim.uv.os_homedir() or '',
    exists = function(folder)
      return vim.uv.fs_stat(folder) ~= nil
    end,
  })
end

return M
