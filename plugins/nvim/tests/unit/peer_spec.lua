local t = require('harness')
local errors = require('agents_toolkit.core.rpc.errors')
local fakes = require('fakes')
local peer_module = require('agents_toolkit.core.rpc.peer')

local transport, clock, logger, peer

t.describe('peer', function()
  t.before_each(function()
    transport, clock, logger = fakes.transport(), fakes.clock(), fakes.logger()
    peer = peer_module.new(transport, clock, logger)
  end)

  t.it('numbers requests 1, 2, 3 and matches answers by id, in any order', function()
    local results = {}
    for index = 1, 3 do
      peer.request('m' .. index, { n = index }, 1000, function(err, result)
        results[index] = err or result
      end)
    end
    t.eq(vim.tbl_map(function(m) return m.id end, transport.messages()), { 1, 2, 3 })
    t.eq(transport.messages()[2], { jsonrpc = '2.0', id = 2, method = 'm2', params = { n = 2 } })
    transport.receive({ jsonrpc = '2.0', id = 3, result = 'third' })
    transport.receive({ jsonrpc = '2.0', id = 1, result = { first = true } })
    t.eq(results, { { first = true }, nil, 'third' })
  end)

  t.it('hands an error answer to the request as an rpc error with its kind', function()
    local got
    peer.request('ide.attach', {}, 1000, function(err) got = err end)
    transport.receive({ jsonrpc = '2.0', id = 1, error = { code = -32000, message = 'no', data = { kind = 'invalidArgument' } } })
    t.truthy(errors.is(got, 'rpc'))
    t.eq({ got.code, got.message, errors.kind(got) }, { -32000, 'no', 'invalidArgument' })
  end)

  t.it('times a request out once, and ignores a late answer', function()
    local calls = {}
    peer.request('slow', nil, 500, function(err) calls[#calls + 1] = err end)
    clock.advance(499)
    t.eq(#calls, 0)
    clock.advance(1)
    t.eq(#calls, 1)
    t.truthy(errors.is(calls[1], 'timeout'))
    t.contains(calls[1].message, 'slow was not answered within 500 ms')
    transport.receive({ jsonrpc = '2.0', id = 1, result = 'late' })
    t.eq(#calls, 1)
    t.truthy(logger.has('An answer for no waiting request'))
  end)

  t.it('fails waiting requests when the connection ends, and new ones at once', function()
    local got, after
    peer.request('m', nil, 1000, function(err) got = err end)
    local closed_with = 'not yet'
    peer.on_close(function(err) closed_with = err end)
    transport.drop('EOF')
    t.truthy(errors.is(got, 'closed'))
    t.contains(got.message, 'EOF')
    t.eq(closed_with, 'EOF')
    t.truthy(peer.is_closed())
    peer.request('m', nil, 1000, function(err) after = err end)
    t.truthy(errors.is(after, 'closed'))
    t.eq(clock.pending(), 0)
    t.falsy(peer.notify('n', {}))
  end)

  t.it('fails a request whose write fails', function()
    transport.fail_sends = true
    local got
    peer.request('m', nil, 1000, function(err) got = err end)
    t.truthy(errors.is(got, 'closed'))
  end)

  t.it('answers the other side\'s requests with the handler\'s result', function()
    peer.on_request('ide.focus', function(params) return peer_module.reply({ shown = params.launch == 'a' }) end)
    transport.receive({ jsonrpc = '2.0', id = 7, method = 'ide.focus', params = { launch = 'a' } })
    t.eq(transport.last(), { jsonrpc = '2.0', id = 7, result = { shown = true } })
  end)

  t.it('runs after_send only after the answer was written', function()
    local timeline = {}
    transport = fakes.transport(timeline)
    peer = peer_module.new(transport, clock, logger)
    peer.on_request('ide.close', function()
      return peer_module.reply({ closing = true }, function() timeline[#timeline + 1] = 'after' end)
    end)
    transport.receive({ jsonrpc = '2.0', id = 1, method = 'ide.close', params = {} })
    t.eq(timeline, { 'sent {"closing":true}', 'after' })
  end)

  t.it('answers later when the handler says so, once, after_send after the answer', function()
    local respond
    local timeline = {}
    transport = fakes.transport(timeline)
    peer = peer_module.new(transport, clock, logger)
    peer.on_request('ide.open', function()
      return peer_module.later(function(callback) respond = callback end)
    end)
    transport.receive({ jsonrpc = '2.0', id = 9, method = 'ide.open', params = {} })
    t.eq(#transport.sent, 0, 'no answer yet')
    respond(peer_module.reply({ opened = true }, function() timeline[#timeline + 1] = 'after' end))
    respond(peer_module.reply({ opened = false }))
    t.eq(transport.messages(), { { jsonrpc = '2.0', id = 9, result = { opened = true } } })
    t.eq(timeline, { 'sent {"opened":true}', 'after' })
  end)

  t.it('answers with an error when a later answer fails to start', function()
    peer.on_request('m', function()
      return peer_module.later(function() error(errors.rpc(-32602, 'bad'), 0) end)
    end)
    transport.receive({ jsonrpc = '2.0', id = 4, method = 'm' })
    t.eq(transport.last().error, { code = -32602, message = 'bad' })
  end)

  t.it('answers errors: unknown method, a raised rpc error, any other raised error', function()
    peer.on_request('bad', function() error(errors.rpc(-32602, 'launch is missing'), 0) end)
    peer.on_request('broken', function() error('boom', 0) end)
    transport.receive({ jsonrpc = '2.0', id = 1, method = 'nope' })
    transport.receive({ jsonrpc = '2.0', id = 2, method = 'bad' })
    transport.receive({ jsonrpc = '2.0', id = 3, method = 'broken' })
    local answers = transport.messages()
    t.eq(answers[1].error, { code = -32601, message = 'No method nope.' })
    t.eq(answers[2].error, { code = -32602, message = 'launch is missing' })
    t.eq(answers[3].error, { code = -32603, message = 'boom' })
    t.truthy(logger.has('Answering broken: boom'))
  end)

  t.it('answers an unreadable line with an error of id null', function()
    transport.receive('{nope')
    t.eq(transport.last().error.code, -32700)
    t.eq(transport.last().id, vim.NIL)
    t.truthy(logger.has('Unreadable message from the backend'))
  end)

  t.it('delivers notifications and sends its own', function()
    local got
    peer.on_notification('ping', function(params) got = params end)
    transport.receive({ jsonrpc = '2.0', method = 'ping', params = { x = 1 } })
    transport.receive({ jsonrpc = '2.0', method = 'unknown' })
    t.eq(got, { x = 1 })
    t.truthy(peer.notify('ide.tabClosed', { launch = 'a' }))
    t.eq(transport.last(), { jsonrpc = '2.0', method = 'ide.tabClosed', params = { launch = 'a' } })
  end)

  t.it('logs an error answer without id', function()
    transport.receive({ jsonrpc = '2.0', id = vim.NIL, error = { code = -32700, message = 'bad line' } })
    t.truthy(logger.has('The backend reported an error: bad line'))
  end)

  t.it('closes once and tells its listeners', function()
    local calls = 0
    peer.on_close(function() calls = calls + 1 end)
    peer.close()
    peer.close()
    t.eq(calls, 1)
    t.truthy(transport.closed)
  end)
end)
