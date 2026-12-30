-- Runs the plugin's tests in headless Neovim, with nothing to download:
--   nvim --headless --clean -l tests/run.lua                # unit tests here, then the integration tests in a new Neovim
--   nvim --headless --clean -l tests/run.lua unit           # unit tests only
--   nvim --headless --clean -l tests/run.lua integration    # integration tests only
--   nvim --headless --clean -l tests/run.lua unit peer      # only tests whose name contains "peer"
-- Exits 0 when every test passed, else 1.
local tests = vim.fn.fnamemodify(debug.getinfo(1, 'S').source:sub(2), ':p:h')
local root = vim.fn.fnamemodify(tests, ':h')
package.path = table.concat({ tests .. '/?.lua', tests .. '/integration/?.lua', package.path }, ';')

local harness = require('harness')
local mode, filter = arg[1] or 'all', arg[2]

--- The plugin's root, for tests that read its files or copy it.
_G.AGENTS_TOOLKIT_PLUGIN_ROOT = root

local function run_specs(folder, label)
  local files = vim.fn.globpath(tests .. '/' .. folder, '*_spec.lua', false, true)
  table.sort(files)
  for _, file in ipairs(files) do
    dofile(file)
  end
  harness.write(string.format('%s tests (Neovim %s)\n', label, tostring(vim.version())))
  local passed, failed, skipped = harness.run(filter)
  local skips = skipped > 0 and string.format(', %d skipped', skipped) or ''
  harness.write(string.format('%s: %d passed, %d failed%s\n\n', label, passed, failed, skips))
  return failed
end

local function run_unit()
  -- The unit tests load the plugin from this folder.
  vim.opt.runtimepath:prepend(root)
  return run_specs('unit', 'Unit')
end

local function run_integration()
  -- The integration tests install a copy as the tray does and load it from there: this folder is not on the path.
  return run_specs('integration', 'Integration')
end

--- The integration tests in a Neovim of their own (they need a fresh one: no plugin loaded from this folder).
local function run_integration_apart()
  local command = { vim.v.progpath, '--headless', '--clean', '-l', tests .. '/run.lua', 'integration' }
  if filter ~= nil then
    command[#command + 1] = filter
  end
  local result = vim.system(command, {
    text = true,
    stdout = function(_, data)
      if data then
        io.stdout:write(data)
      end
    end,
    stderr = function(_, data)
      if data then
        io.stderr:write(data)
      end
    end,
  }):wait()
  return result.code == 0 and 0 or 1
end

local failed
if mode == 'unit' then
  failed = run_unit()
elseif mode == 'integration' then
  failed = run_integration()
else
  failed = run_unit() + run_integration_apart()
end
io.stdout:flush()
os.exit(failed == 0 and 0 or 1)
