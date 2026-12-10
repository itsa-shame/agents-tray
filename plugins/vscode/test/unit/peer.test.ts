import * as assert from 'assert/strict';
import { reply, RpcPeer } from '../../src/core/rpc/peer';
import { ConnectionClosedError, RpcCodes, RpcError, RpcTimeoutError } from '../../src/core/rpc/rpcError';
import { FakeClock, FakeLogger, flushPromises } from './fakes';
import { MemoryTransport, rpcFailure, transportPair } from './rpcFakes';

function setup() {
  const clock = new FakeClock();
  const [left, right] = transportPair();
  const a = new RpcPeer(left, clock, new FakeLogger());
  const b = new RpcPeer(right, clock, new FakeLogger());
  return { clock, left, right, a, b };
}

/** A peer whose other end is driven by hand: lines in, sent lines out. */
function single() {
  const clock = new FakeClock();
  const transport = new MemoryTransport();
  const logger = new FakeLogger();
  const peer = new RpcPeer(transport, clock, logger);
  return { clock, transport, logger, peer };
}

describe('RpcPeer', () => {
  it('sends requests with integer ids counting up, and matches answers by id', async () => {
    const { transport, peer } = single();
    const first = peer.request('m', { n: 1 }, 1000);
    const second = peer.request('m', undefined, 1000);
    assert.deepEqual(transport.messages(), [
      { jsonrpc: '2.0', id: 1, method: 'm', params: { n: 1 } },
      { jsonrpc: '2.0', id: 2, method: 'm' },
    ]);

    transport.receive('{"jsonrpc":"2.0","id":2,"result":"two"}\n');
    transport.receive('{"jsonrpc":"2.0","id":1,"result":"one"}');
    assert.equal(await first, 'one');
    assert.equal(await second, 'two');
  });

  it('carries requests both ways on one connection at the same time', async () => {
    const { a, b } = setup();
    a.onRequest('ping', (params) => reply({ from: 'a', got: params }));
    b.onRequest('ping', (params) => reply({ from: 'b', got: params }));

    const [fromB, fromA] = await Promise.all([a.request('ping', 1, 1000), b.request('ping', 2, 1000)]);

    assert.deepEqual(fromB, { from: 'b', got: 1 });
    assert.deepEqual(fromA, { from: 'a', got: 2 });
  });

  it('turns an error answer into an RpcError with its code, message and data.kind', async () => {
    const { a, b } = setup();
    b.onRequest('ide.attach', () => {
      throw new RpcError(RpcCodes.refused, 'Protocol 9 is not spoken here.', { kind: 'invalidArgument' });
    });
    const failure = await a.request('ide.attach', {}, 1000).catch((error: unknown) => error);
    assert.ok(failure instanceof RpcError);
    assert.equal(failure.code, -32000);
    assert.equal(failure.kind, 'invalidArgument');
    assert.match(failure.message, /Protocol 9/);
  });

  it('answers an unknown method with -32601 and a handler that throws with -32603', async () => {
    const { a, b } = setup();
    b.onRequest('broken', () => {
      throw new Error('boom');
    });
    const unknown = await rpcFailure(a.request('nope', {}, 1000));
    const broken = await rpcFailure(a.request('broken', {}, 1000));
    assert.equal(unknown.code, RpcCodes.methodNotFound);
    assert.equal(broken.code, RpcCodes.internalError);
    assert.match(broken.message, /boom/);
  });

  it('answers a line that is not JSON with -32700 and id null, and keeps going', async () => {
    const { transport, peer } = single();
    peer.onRequest('echo', (params) => reply(params));
    transport.receive('this is not json');
    transport.receive('{"jsonrpc":"2.0","id":7,"method":"echo","params":"hi"}');
    await flushPromises();
    assert.deepEqual(transport.messages(), [
      { jsonrpc: '2.0', id: null, error: { code: -32700, message: 'The line is not JSON.' } },
      { jsonrpc: '2.0', id: 7, result: 'hi' },
    ]);
  });

  it('delivers notifications both ways, and ignores unknown ones', async () => {
    const { a, b } = setup();
    const got: unknown[] = [];
    b.onNotification('ide.tabClosed', (params) => got.push(params));
    assert.equal(await a.notify('ide.tabClosed', { launch: 'x' }), true);
    await a.notify('unknown.thing', {});
    await flushPromises();
    assert.deepEqual(got, [{ launch: 'x' }]);
  });

  it('runs afterSend only once the answer was written', async () => {
    const { transport, peer } = single();
    const order: string[] = [];
    const send = transport.send.bind(transport);
    transport.send = async (line) => {
      await send(line);
      order.push('sent');
    };
    peer.onRequest('ide.close', () => reply({ closing: true }, () => order.push('after')));
    transport.receive('{"jsonrpc":"2.0","id":1,"method":"ide.close","params":{}}');
    await flushPromises();
    assert.deepEqual(order, ['sent', 'after']);
  });

  it('does not run afterSend when the answer could not be written', async () => {
    const { transport, peer } = single();
    let ran = false;
    transport.failSends = true;
    peer.onRequest('ide.close', () => reply({ closing: true }, () => (ran = true)));
    transport.receive('{"jsonrpc":"2.0","id":1,"method":"ide.close","params":{}}');
    await flushPromises();
    assert.equal(ran, false);
  });

  it('fails a request that is not answered in time', async () => {
    const { clock, peer } = single();
    const waiting = peer.request('slow', {}, 3000).catch((error: unknown) => error);
    clock.advance(2999);
    clock.advance(1);
    assert.ok((await waiting) instanceof RpcTimeoutError);
    assert.equal(clock.pending, 0);
  });

  it('fails every waiting request when the connection closes, and refuses new ones', async () => {
    const { clock, transport, peer } = single();
    let closedEvents = 0;
    peer.onClose(() => closedEvents++);
    const waiting = peer.request('m', {}, 1000).catch((error: unknown) => error);
    transport.close();
    assert.ok((await waiting) instanceof ConnectionClosedError);
    assert.ok(peer.isClosed);
    assert.equal(closedEvents, 1);
    assert.equal(clock.pending, 0, 'the timeout is cleared');
    assert.ok((await peer.request('m', {}, 1000).catch((error: unknown) => error)) instanceof ConnectionClosedError);
    assert.equal(await peer.notify('m', {}), false);
  });

  it('logs an answer for no waiting request instead of failing', () => {
    const { logger, transport } = single();
    transport.receive('{"jsonrpc":"2.0","id":99,"result":1}');
    assert.match(logger.lines.join('\n'), /no waiting request/);
  });
});
