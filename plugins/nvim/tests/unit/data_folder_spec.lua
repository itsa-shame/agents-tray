local t = require('harness')
local data_folder = require('agents_toolkit.core.data_folder')

local function folder(env, os, home)
  return data_folder.data_folder({
    getenv = function(name)
      return env[name]
    end,
    os = os,
    home = home,
  })
end

t.describe('data folder', function()
  t.it('takes AGENTS_TOOLKIT_DATA first, on every OS', function()
    for _, os in ipairs({ 'windows', 'macos', 'linux' }) do
      local env = { AGENTS_TOOLKIT_DATA = '/tmp/tray-data', LOCALAPPDATA = 'C:\\x', XDG_DATA_HOME = '/x' }
      t.eq(folder(env, os, '/home/user'), '/tmp/tray-data', os)
    end
  end)

  t.it('ignores an empty AGENTS_TOOLKIT_DATA', function()
    local env = { AGENTS_TOOLKIT_DATA = '', LOCALAPPDATA = 'C:\\Users\\user\\AppData\\Local' }
    t.eq(folder(env, 'windows', 'C:\\Users\\user'), 'C:\\Users\\user\\AppData\\Local\\AgentsToolkit')
  end)

  t.it('uses %LOCALAPPDATA% on Windows, else the profile\'s AppData\\Local', function()
    t.eq(folder({ LOCALAPPDATA = 'D:\\Local' }, 'windows', 'C:\\Users\\user'), 'D:\\Local\\AgentsToolkit')
    t.eq(folder({}, 'windows', 'C:\\Users\\user'), 'C:\\Users\\user\\AppData\\Local\\AgentsToolkit')
  end)

  t.it('uses Application Support on macOS', function()
    t.eq(folder({ XDG_DATA_HOME = '/x' }, 'macos', '/Users/user'), '/Users/user/Library/Application Support/AgentsToolkit')
  end)

  t.it('uses an absolute XDG_DATA_HOME on Linux, else ~/.local/share', function()
    t.eq(folder({ XDG_DATA_HOME = '/data/xdg' }, 'linux', '/home/user'), '/data/xdg/AgentsToolkit')
    t.eq(folder({ XDG_DATA_HOME = 'relative/xdg' }, 'linux', '/home/user'), '/home/user/.local/share/AgentsToolkit')
    t.eq(folder({}, 'linux', '/home/user'), '/home/user/.local/share/AgentsToolkit')
  end)

  t.it('puts the backend\'s instance folder under <data>/backend', function()
    t.eq(data_folder.backend_folder('/home/user/.local/share/AgentsToolkit', 'linux'),
      '/home/user/.local/share/AgentsToolkit/backend')
    t.eq(data_folder.backend_folder('C:\\Users\\user\\AppData\\Local\\AgentsToolkit', 'windows'),
      'C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\backend')
  end)

  t.it('reads this Neovim\'s environment', function()
    local saved = vim.env.AGENTS_TOOLKIT_DATA
    vim.env.AGENTS_TOOLKIT_DATA = 'X:\\tray'
    local ok, value = pcall(data_folder.current, 'windows')
    vim.env.AGENTS_TOOLKIT_DATA = saved
    t.truthy(ok, value)
    t.eq(value, 'X:\\tray')
  end)
end)
