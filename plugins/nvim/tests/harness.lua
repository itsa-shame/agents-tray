-- A tiny test framework for headless Neovim: describe/it, before_each/after_each, a few assertions.
local M = {}

local suites = {}
local current = nil

function M.describe(name, body)
  local suite = { name = name, tests = {}, before = {}, after = {} }
  local outer = current
  current = suite
  body()
  current = outer
  suites[#suites + 1] = suite
end

function M.it(name, body)
  assert(current ~= nil, 'it() outside describe()')
  current.tests[#current.tests + 1] = { name = name, body = body }
end

function M.before_each(body)
  current.before[#current.before + 1] = body
end

function M.after_each(body)
  current.after[#current.after + 1] = body
end

local function fail(text, level)
  error(text, (level or 1) + 2)
end

local SKIP = {}

--- Ends the current test as skipped, with the reason shown.
function M.skip(reason)
  error(setmetatable({ reason = reason }, SKIP), 0)
end

local function skipped(err)
  return type(err) == 'table' and getmetatable(err) == SKIP
end

--- Deep equality, with both values shown when they differ.
function M.eq(actual, expected, label)
  if not vim.deep_equal(actual, expected) then
    fail(string.format('%sexpected %s, got %s', label and (label .. ': ') or '', vim.inspect(expected),
      vim.inspect(actual)))
  end
end

function M.neq(actual, unexpected, label)
  if vim.deep_equal(actual, unexpected) then
    fail(string.format('%sdid not expect %s', label and (label .. ': ') or '', vim.inspect(unexpected)))
  end
end

function M.truthy(value, label)
  if not value then
    fail((label or 'value') .. ' is not truthy: ' .. vim.inspect(value))
  end
end

function M.falsy(value, label)
  if value then
    fail((label or 'value') .. ' is not falsy: ' .. vim.inspect(value))
  end
end

--- `text` contains `part` (plain text).
function M.contains(text, part, label)
  if type(text) ~= 'string' or not text:find(part, 1, true) then
    fail(string.format('%s%s does not contain %s', label and (label .. ': ') or '', vim.inspect(text), vim.inspect(part)))
  end
end

--- `body` raises an error whose text contains `part`.
function M.raises(body, part)
  local ok, err = pcall(body)
  if ok then
    fail('expected an error')
  end
  if part ~= nil then
    M.contains(tostring(type(err) == 'table' and err.message or err), part)
  end
end

--- Waits (running Neovim's event loop) until `condition()` is true; fails after `ms`.
function M.wait_for(condition, ms, label)
  if not vim.wait(ms or 5000, condition, 20) then
    fail('timed out waiting for ' .. (label or 'a condition'))
  end
end

local function write(text)
  io.stdout:write(text)
  io.stdout:flush()
end

local function run_hooks(hooks)
  for _, hook in ipairs(hooks) do
    hook()
  end
end

--- Runs every registered test (whose "suite test" name contains `filter`, when given).
--- Returns passed, failed, skipped.
function M.run(filter)
  local passed, failed, skips = 0, 0, 0
  for _, suite in ipairs(suites) do
    for _, test in ipairs(suite.tests) do
      local name = suite.name .. ' ' .. test.name
      if filter == nil or name:find(filter, 1, true) then
        local ok, err = xpcall(function()
          run_hooks(suite.before)
          test.body()
        end, function(raised)
          return skipped(raised) and raised or debug.traceback(raised)
        end)
        local cleaned, cleanup_err = pcall(run_hooks, suite.after)
        if not ok and skipped(err) and cleaned then
          skips = skips + 1
          write('  skip  ' .. name .. ' (' .. err.reason .. ')\n')
        elseif ok and cleaned then
          passed = passed + 1
          write('  ok    ' .. name .. '\n')
        else
          failed = failed + 1
          write('  FAIL  ' .. name .. '\n        ' .. tostring(ok and cleanup_err or err):gsub('\n', '\n        ') .. '\n')
        end
      end
    end
  end
  suites = {}
  return passed, failed, skips
end

M.write = write

return M
