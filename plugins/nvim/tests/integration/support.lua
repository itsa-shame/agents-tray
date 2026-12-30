-- What the integration tests stand on: the plugin installed as the tray installs it, a fake backend on the real channel
-- of a temporary data folder, and a fake tray CLI. The fake backend names the channel and frames its lines with its own
-- code: it shares nothing with the plugin's endpoint, framing or peer.
local M = {}

M.windows = vim.fn.has('win32') == 1
M.separator = M.windows and '\\' or '/'

function M.join(...)
  return table.concat({ ... }, M.separator)
end

--- A new empty folder under the system's temporary folder.
function M.temp_folder(name)
  local base = vim.fn.fnamemodify(vim.fn.tempname(), ':p')
  local path = M.join(base, name)
  vim.fn.mkdir(path, 'p')
  -- Spelled as Neovim reports it: macOS's temporary folder is behind a link (/var -> /private/var).
  return vim.uv.fs_realpath(path) or path
end

--- Folders compared as the plugin must: separators and trailing ones aside, case aside on Windows and macOS.
function M.same_folder(a, b)
  local function plain(path)
    local text = path:gsub('\\', '/'):gsub('/+$', '')
    return (M.windows or vim.fn.has('mac') == 1) and text:lower() or text
  end
  return type(a) == 'string' and type(b) == 'string' and plain(a) == plain(b)
end

local function copy_tree(from, to)
  vim.fn.mkdir(to, 'p')
  for name, kind in vim.fs.dir(from) do
    local source, target = from .. '/' .. name, to .. '/' .. name
    if kind == 'directory' then
      copy_tree(source, target)
    else
      assert(vim.uv.fs_copyfile(source, target))
    end
  end
end

--- The package's folder under a `site` folder.
function M.package_folder(site)
  return M.join(site, 'pack', 'agents-toolkit', 'start', 'agents-toolkit-launcher')
end

--- Copies plugin/, lua/, doc/, loader/ and VERSION into `<site>/pack/agents-toolkit/start/agents-toolkit-launcher/`, as the
--- tray does (a new temporary `site` when none is given); returns the site folder (for 'packpath') and the plugin's.
function M.install(root, site)
  site = site or M.temp_folder('site')
  local target = M.package_folder(site)
  for _, part in ipairs({ 'plugin', 'lua', 'doc', 'loader' }) do
    copy_tree(root .. '/' .. part, target .. '/' .. part)
  end
  assert(vim.uv.fs_copyfile(root .. '/VERSION', target .. '/VERSION'))
  return site, target
end

--- Installs the loader as the tray does: `<site>/plugin/agents-toolkit-launcher.lua`, a copy of the package's loader/.
function M.install_loader(root, site)
  vim.fn.mkdir(M.join(site, 'plugin'), 'p')
  local target = M.join(site, 'plugin', 'agents-toolkit-launcher.lua')
  assert(vim.uv.fs_copyfile(root .. '/loader/agents-toolkit-launcher.lua', target))
  return target
end

--- snacks.nvim for the tests: `.tests/snacks.nvim` (git-ignored; scripts/ci-linux.sh clones it), or nil.
function M.snacks_folder(root)
  local folder = root .. '/.tests/snacks.nvim'
  return vim.fn.filereadable(folder .. '/lua/snacks/init.lua') == 1 and folder or nil
end

--- A fake LazyVim global, as Lua code (for child Neovims too): LazyVim.root.get({ buf }) gives
--- `_G.AGENTS_TOOLKIT_TEST_ROOTS[buf]`, else the global working folder.
M.FAKE_LAZYVIM = [[
_G.AGENTS_TOOLKIT_TEST_ROOTS = _G.AGENTS_TOOLKIT_TEST_ROOTS or {}
_G.LazyVim = _G.LazyVim or {
  root = setmetatable({
    get = function(opts)
      return _G.AGENTS_TOOLKIT_TEST_ROOTS[opts and opts.buf or vim.api.nvim_get_current_buf()] or vim.fn.getcwd(-1, -1)
    end,
  }, { __call = function(self, opts) return self.get(opts) end }),
}
]]

--- Puts snacks.nvim on 'runtimepath' and the fake LazyVim in place in this Neovim; false without snacks.nvim.
function M.lazyvim_here(root)
  local snacks = M.snacks_folder(root)
  if snacks == nil then
    return false
  end
  vim.opt.runtimepath:prepend(snacks)
  assert(loadstring(M.FAKE_LAZYVIM))()
  require('snacks')
  return true
end

--- The backend's channel for a data folder, computed here on its own (docs/protocol/ide-helpers.md, "The channel").
function M.endpoint(data)
  if M.windows then
    local folder = vim.fn.toupper(data .. '\\backend')
    return '\\\\.\\pipe\\AgentsToolkit-' .. vim.fn.sha256(folder):sub(1, 16)
  end
  vim.fn.mkdir(data .. '/backend', 'p')
  return data .. '/backend/backend.sock'
end

--- A data folder whose channel fits: a Unix socket path must stay short (about 104 bytes on macOS).
function M.data_folder()
  local data = M.temp_folder('data')
  if not M.windows and #data > 80 then
    data = '/tmp/agents-toolkit-nvim-test-' .. vim.fn.getpid()
    vim.fn.mkdir(data, 'p')
  end
  return data
end

--- A fake `agents-toolkit-cli`: waiting(folder, launch) is a command that writes its working folder to cli-started.txt
--- and waits until it is stopped; exiting() one that ends at once. Windows: a copy of this Neovim (with its DLLs)
--- run headless; elsewhere: a shell script.
function M.fake_cli(folder)
  local bin = M.join(folder, 'bin')
  vim.fn.mkdir(bin, 'p')
  if M.windows then
    local exe = M.join(bin, 'agents-toolkit-cli.exe')
    assert(vim.uv.fs_copyfile(vim.v.progpath, exe))
    for _, dll in ipairs(vim.fn.globpath(vim.fn.fnamemodify(vim.v.progpath, ':h'), '*.dll', false, true)) do
      assert(vim.uv.fs_copyfile(dll, M.join(bin, vim.fn.fnamemodify(dll, ':t'))))
    end
    local headless = { exe, 'run', '--headless', '-u', 'NONE', '-n', '-i', 'NONE' }
    return {
      path = exe,
      waiting = function()
        return vim.list_extend(vim.list_slice(headless, 1), { '--cmd', 'call writefile([getcwd()], "cli-started.txt")' })
      end,
      exiting = function()
        return vim.list_extend(vim.list_slice(headless, 1), { '-c', 'qa!' })
      end,
    }
  end
  local script = M.join(bin, 'agents-toolkit-cli')
  vim.fn.writefile({
    '#!/bin/sh',
    '# A fake agents-toolkit-cli for the tests: "run exit" ends at once, any other run writes its folder and waits.',
    'pwd > cli-started.txt',
    'if [ "$2" = "exit" ]; then exit 0; fi',
    'exec sleep 600',
  }, script)
  assert(vim.uv.fs_chmod(script, 493)) -- 0755
  return {
    path = script,
    waiting = function(cwd, launch)
      return { script, 'run', '--cwd', cwd, '--launch', launch }
    end,
    exiting = function()
      return { script, 'run', 'exit' }
    end,
  }
end

--- A fake backend listening on `endpoint`: it answers ide.attach, records every message, and sends requests.
function M.backend(endpoint)
  local server = assert(vim.uv.new_pipe(false))
  assert(server:bind(endpoint))
  local backend = { messages = {}, connections = 0, next_id = 1000 }
  local client, pending = nil, ''

  local function handle(line)
    local message = vim.json.decode(line)
    backend.messages[#backend.messages + 1] = message
    if message.method == 'ide.attach' and message.id ~= nil then
      backend.send({ jsonrpc = '2.0', id = message.id, result = { protocol = 1, pid = 99, build = 'test' } })
    end
  end

  local function received(connection, err, chunk)
    if err ~= nil or chunk == nil then
      if client == connection then
        client = nil
      end
      if not connection:is_closing() then
        connection:close()
      end
      return
    end
    pending = pending .. chunk
    for line in pending:gmatch('([^\n]*)\n') do
      if line ~= '' then
        handle((line:gsub('\r$', '')))
      end
    end
    pending = pending:match('[^\n]*$')
  end

  assert(server:listen(8, function()
    local connection = vim.uv.new_pipe(false)
    server:accept(connection)
    vim.schedule(function()
      client, pending = connection, ''
      backend.connections = backend.connections + 1
      connection:read_start(function(err, chunk)
        vim.schedule(function()
          received(connection, err, chunk)
        end)
      end)
    end)
  end))

  function backend.send(message)
    assert(client ~= nil, 'no helper is connected')
    client:write(vim.json.encode(message) .. '\n')
  end

  --- Sends a request; returns its id.
  function backend.request(method, params)
    local id = backend.next_id
    backend.next_id = id + 1
    backend.send({ jsonrpc = '2.0', id = id, method = method, params = params })
    return id
  end

  --- The first message after index `from` for which `matches(message)` holds, waiting up to `ms`; and its index.
  function backend.wait(matches, ms, label, from)
    local found, index = nil, nil
    local ok = vim.wait(ms or 5000, function()
      for position = (from or 0) + 1, #backend.messages do
        if matches(backend.messages[position]) then
          found, index = backend.messages[position], position
          return true
        end
      end
      return false
    end, 20)
    assert(ok, 'timed out waiting for ' .. (label or 'a message'))
    return found, index
  end

  --- Sends a request and waits for its answer; returns the answer and its index.
  function backend.ask(method, params, ms)
    local id = backend.request(method, params)
    return backend.wait(function(message)
      return message.id == id and message.method == nil
    end, ms or 5000, 'the answer to ' .. method)
  end

  --- Ends the helper's connection (the backend restarting, say).
  function backend.drop()
    if client ~= nil and not client:is_closing() then
      client:close()
    end
    client = nil
  end

  function backend.close()
    backend.drop()
    if not server:is_closing() then
      server:close()
    end
  end

  return backend
end

return M
