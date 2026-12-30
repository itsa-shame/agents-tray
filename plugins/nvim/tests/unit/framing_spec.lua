local t = require('harness')
local framing = require('agents_toolkit.core.rpc.framing')

local LIMIT = 1024

local function push_all(decoder, chunks)
  local lines = {}
  for _, chunk in ipairs(chunks) do
    local complete, err = decoder.push(chunk)
    assert(complete ~= nil, err)
    vim.list_extend(lines, complete)
  end
  return lines
end

t.describe('framing', function()
  t.it('joins a line split across chunks', function()
    t.eq(push_all(framing.decoder(LIMIT), { '{"a":', '1}', '\n' }), { '{"a":1}' })
  end)

  t.it('splits merged lines and keeps the unfinished rest', function()
    local decoder = framing.decoder(LIMIT)
    t.eq(decoder.push('one\ntwo\nthr'), { 'one', 'two' })
    t.eq(decoder.push('ee\n'), { 'three' })
  end)

  t.it('drops a \\r before \\n, keeps a \\r elsewhere, skips empty lines', function()
    t.eq(push_all(framing.decoder(LIMIT), { 'a\r\n', '\r\n', '\n', 'b\rc\n', 'd\r', '\n' }), { 'a', 'b\rc', 'd' })
  end)

  t.it('keeps a UTF-8 character split across chunks whole', function()
    -- "ü" is \195\188; "€" is \226\130\172.
    t.eq(push_all(framing.decoder(LIMIT), { 'J\195', '\188rgen \226', '\130', '\172\n' }), { 'J\195\188rgen \226\130\172' })
  end)

  t.it('fails a line longer than the limit, finished or not', function()
    local finished = framing.decoder(4)
    local lines, err = finished.push('12345\n')
    t.eq(lines, nil)
    t.contains(err, 'longer than 4 bytes')
    local open = framing.decoder(4)
    t.eq(open.push('1234'), {})
    t.eq(open.push('5'), nil)
  end)

  t.it('writes a message as one line of JSON', function()
    local line = framing.encode_line({ jsonrpc = '2.0', id = 1, method = 'ide.attach', params = { launches = {} } })
    t.eq(line:sub(-1), '\n')
    t.eq(select(2, line:gsub('\n', '')), 1)
    t.eq(vim.json.decode(line), { jsonrpc = '2.0', id = 1, method = 'ide.attach', params = { launches = {} } })
    t.contains(line, '"launches":[]')
  end)
end)
