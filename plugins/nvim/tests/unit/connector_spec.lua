local t = require('harness')
local connector_module = require('agents_toolkit.core.ide.connector')
local fakes = require('fakes')

local LAUNCH = '0123456789abcdef0123456789abcdef'

--- A connect function the test drives: each try takes the next outcome ('refuse' or a transport), or refuses.
local function scripted_connect()
  local script = { outcomes = {}, tries = 0, transports = {} }
  function script.connect(callback)
    script.tries = script.tries + 1
    local outcome = table.remove(script.outcomes, 1)
    if outcome == nil or outcome == 'refuse' then
      callback('ENOENT')
      return
    end
    script.transports[#script.transports + 1] = outcome
    callback(nil, outcome)
  end
  return script
end

local function helper_stub(launches)
  local stub = { configured = 0, attached_calls = {}, launches = launches or {} }
  function stub.configure()
    stub.configured = stub.configured + 1
  end
  function stub.attach_params()
    return { protocol = 1, app = 'neovim', folders = { '/home/user/site' }, launches = stub.launches }
  end
  function stub.attached(peer, sent)
    stub.attached_calls[#stub.attached_calls + 1] = { peer = peer, sent = sent }
  end
  return stub
end

local clock, logger, script, helper, refused, connector

local function start()
  connector = connector_module.start({
    endpoint = 'test-endpoint',
    connect = script.connect,
    clock = clock,
    logger = logger,
    helper = helper,
    on_refused = function(text) refused[#refused + 1] = text end,
  })
end

local function answer_attach(transport, answer)
  local attach = transport.of('ide.attach')[1]
  transport.receive(vim.tbl_extend('force', { jsonrpc = '2.0', id = attach.id }, answer))
end

t.describe('connector', function()
  t.before_each(function()
    clock, logger, script, helper, refused = fakes.clock(), fakes.logger(), scripted_connect(), helper_stub(), {}
  end)
  t.after_each(function()
    if connector then
      connector.dispose()
    end
  end)

  t.it('attaches with the helper\'s parameters', function()
    local transport = fakes.transport()
    script.outcomes = { transport }
    start()
    local attach = transport.of('ide.attach')[1]
    t.eq(attach.params, { protocol = 1, app = 'neovim', folders = { '/home/user/site' }, launches = {} })
    t.eq(helper.configured, 1)
    t.eq(connector.state(), 'connecting')
    answer_attach(transport, { result = { protocol = 1, pid = 42, build = 'b' } })
    t.eq(connector.state(), 'attached')
    t.eq(connector.welcome(), { protocol = 1, pid = 42, build = 'b' })
    t.eq(#helper.attached_calls, 1)
    t.truthy(helper.attached_calls[1].peer ~= nil)
    t.truthy(logger.has('Attached to the Agents Toolkit backend (pid 42, build b)'))
  end)

  t.it('tries again every 2 s while there is no backend, logging the outage once', function()
    start()
    t.eq(script.tries, 1)
    clock.advance(1999)
    t.eq(script.tries, 1)
    clock.advance(1)
    t.eq(script.tries, 2)
    clock.advance(2000 * 5)
    t.eq(script.tries, 7)
    t.eq(logger.count('No Agents Toolkit backend at test-endpoint'), 1)
    t.eq(connector.state(), 'connecting')
  end)

  t.it('connects as soon as the backend appears, then logs a new outage again', function()
    local transport = fakes.transport()
    script.outcomes = { 'refuse', transport }
    start()
    clock.advance(2000)
    answer_attach(transport, { result = { pid = 1 } })
    t.eq(connector.state(), 'attached')
    transport.drop('EOF')
    t.eq(connector.state(), 'connecting')
    t.eq(helper.attached_calls[#helper.attached_calls].peer, nil)
    t.truthy(logger.has('The connection to the Agents Toolkit backend ended'))
    clock.advance(2000)
    t.eq(script.tries, 3)
  end)

  t.it('attaches again after the connection is lost, with the launches it still runs', function()
    local first, second = fakes.transport(), fakes.transport()
    script.outcomes = { first, second }
    start()
    answer_attach(first, { result = { pid = 1 } })
    helper.launches = { LAUNCH }
    first.drop(nil)
    clock.advance(2000)
    t.eq(second.of('ide.attach')[1].params.launches, { LAUNCH })
    answer_attach(second, { result = { pid = 2 } })
    t.eq(connector.welcome().pid, 2)
    t.eq(helper.configured, 2)
  end)

  t.it('stops for good when the backend refuses the protocol, telling the user once', function()
    local transport = fakes.transport()
    script.outcomes = { transport }
    start()
    answer_attach(transport, { error = { code = -32000, message = 'protocol 1 unknown', data = { kind = 'invalidArgument' } } })
    t.eq(connector.state(), 'refused')
    t.eq(#refused, 1)
    t.contains(refused[1], 'refused protocol 1')
    t.truthy(transport.closed)
    clock.advance(60 * 60 * 1000)
    t.eq(script.tries, 1)
    t.eq(clock.pending(), 0)
    connector.dispose()
    t.eq(connector.state(), 'refused')
  end)

  t.it('tries again after 30 s when the attach fails another way (an older backend)', function()
    local first, second = fakes.transport(), fakes.transport()
    script.outcomes = { first, second }
    start()
    answer_attach(first, { error = { code = -32601, message = 'No method ide.attach.' } })
    t.truthy(first.closed)
    clock.advance(29999)
    t.eq(script.tries, 1)
    clock.advance(1)
    t.eq(script.tries, 2)
    t.eq(#refused, 0)
  end)

  t.it('gives up an attach not answered in 10 s and tries again 2 s later', function()
    local first, second = fakes.transport(), fakes.transport()
    script.outcomes = { first, second }
    start()
    clock.advance(10000)
    t.truthy(first.closed)
    t.truthy(logger.has('ide.attach was not answered'))
    clock.advance(2000)
    t.eq(script.tries, 2)
    t.eq(#second.of('ide.attach'), 1)
  end)

  t.it('tries again 2 s after a connection that ends before the attach is answered', function()
    local first = fakes.transport()
    script.outcomes = { first }
    start()
    first.drop('reset')
    clock.advance(2000)
    t.eq(script.tries, 2)
  end)

  t.it('says why it is not attached, until it is', function()
    local first, second = fakes.transport(), fakes.transport()
    script.outcomes = { 'refuse', first, second }
    start()
    t.contains(connector.problem(), 'No Agents Toolkit backend at test-endpoint (ENOENT)')
    clock.advance(2000)
    answer_attach(first, { error = { code = -32601, message = 'No method ide.attach.' } })
    t.contains(connector.problem(), 'did not accept ide.attach (No method ide.attach.)')
    clock.advance(30000)
    answer_attach(second, { result = {} })
    t.eq(connector.problem(), nil)
  end)

  t.it('stops trying and closes the connection when disposed', function()
    local transport = fakes.transport()
    script.outcomes = { transport }
    start()
    answer_attach(transport, { result = {} })
    connector.dispose()
    t.truthy(transport.closed)
    t.eq(connector.state(), 'stopped')
    clock.advance(10000)
    t.eq(script.tries, 1)
  end)
end)
