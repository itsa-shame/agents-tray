-- The tray's data folder and the backend's instance folder in it: the same rules as the VS Code extension
-- (plugins/vscode/src/core/dataFolder.ts) and the backend's AppPaths.
local constants = require('agents_tray.core.constants')
local paths = require('agents_tray.core.paths')

local M = {}

--- The tray's data folder.
--- `source` = { getenv = function(name): string|nil, os = 'windows'|'macos'|'linux', home = string }.
--- AGENTS_TRAY_DATA when set (and not empty), else `%LOCALAPPDATA%\AgentsTray` (Windows; the profile's AppData\Local
--- without LOCALAPPDATA), `~/Library/Application Support/AgentsTray` (macOS), `$XDG_DATA_HOME/AgentsTray` when that is
--- absolute, else `~/.local/share/AgentsTray` (Linux and the rest).
function M.data_folder(source)
  local getenv, os, home = source.getenv, source.os, source.home
  local override = getenv(constants.DATA_FOLDER_ENV)
  if override ~= nil and override ~= '' then
    return override
  end

  if os == 'windows' then
    local local_app_data = getenv('LOCALAPPDATA')
    local base = (local_app_data ~= nil and local_app_data ~= '') and local_app_data
      or paths.join(os, home, 'AppData', 'Local')
    return paths.join(os, base, constants.DATA_FOLDER_NAME)
  end
  if os == 'macos' then
    return paths.join(os, home, 'Library', 'Application Support', constants.DATA_FOLDER_NAME)
  end

  local xdg = getenv('XDG_DATA_HOME')
  local base = (xdg ~= nil and paths.is_absolute(xdg, os)) and xdg or paths.join(os, home, '.local', 'share')
  return paths.join(os, base, constants.DATA_FOLDER_NAME)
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
  })
end

return M
