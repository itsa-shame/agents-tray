-- The plugin as the tray installs it: VERSION, the help tags, only plugin/, lua/, doc/, loader/ and VERSION needed.
local t = require('harness')
local version = require('agents_toolkit.version')

local root = _G.AGENTS_TOOLKIT_PLUGIN_ROOT

local function read(path)
  local file = assert(io.open(path, 'rb'))
  local text = file:read('*a')
  file:close()
  return text
end

t.describe('package', function()
  t.it('has a VERSION file holding exactly the version of version.lua', function()
    t.eq(read(root .. '/VERSION'), version.plugin)
    t.eq(version.plugin, '2.1.0')
  end)

  t.it('ships help tags that match doc/agents-toolkit.txt', function()
    local copy = vim.fn.tempname()
    vim.fn.mkdir(copy, 'p')
    vim.fn.writefile(vim.fn.readfile(root .. '/doc/agents-toolkit.txt'), copy .. '/agents-toolkit.txt')
    vim.cmd('helptags ' .. vim.fn.fnameescape(copy))
    t.eq(vim.fn.readfile(root .. '/doc/tags'), vim.fn.readfile(copy .. '/tags'), 'doc/tags (run :helptags doc)')
    vim.fn.delete(copy, 'rf')
  end)

  t.it('has a loader that needs nothing but the package', function()
    local text = read(root .. '/loader/agents-toolkit-launcher.lua')
    t.falsy(text:find('require', 1, true), 'the loader requires nothing')
    t.contains(text, "'/site/pack/agents-toolkit/start/agents-toolkit-launcher'")
    t.contains(text, "'/plugin/agents_toolkit.lua'")
    t.contains(text, 'vim.g.loaded_agents_toolkit ~= nil')
  end)

  t.it('needs nothing outside plugin/, lua/, doc/, loader/ and VERSION at run time', function()
    local sources = vim.fn.globpath(root, 'plugin/**/*.lua', false, true)
    vim.list_extend(sources, vim.fn.globpath(root, 'lua/**/*.lua', false, true))
    t.truthy(#sources > 10)
    for _, file in ipairs(sources) do
      local text = read(file)
      for module in text:gmatch("require%('([^']+)'%)") do
        t.truthy(module:match('^agents_toolkit') ~= nil, file .. ' requires ' .. module)
        local path = root .. '/lua/' .. module:gsub('%.', '/')
        t.truthy(vim.uv.fs_stat(path .. '.lua') or vim.uv.fs_stat(path .. '/init.lua'), file .. ': ' .. module)
      end
    end
  end)

  t.it('holds no path of the home folder it runs in', function()
    local files = vim.fn.globpath(root, '**/*', false, true)
    vim.list_extend(files, { root .. '/.gitignore' })
    local home = vim.uv.os_homedir()
    -- The test data's neutral homes: a machine whose home is one of them has no personal path to leak.
    local neutral = { ['/home/user'] = true, ['/Users/user'] = true, ['C:\\Users\\user'] = true }
    if home == nil or neutral[home] then
      t.skip('the home folder is one of the test data\'s neutral ones')
    end
    for _, file in ipairs(files) do
      if vim.fn.isdirectory(file) == 0 and not file:find('[\\/]%.tests[\\/]') then
        local text = read(file)
        t.falsy(home ~= nil and #home > 3 and text:find(home, 1, true), file .. ' holds the home folder')
      end
    end
  end)
end)
