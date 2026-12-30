import * as assert from 'assert/strict';
import { ATTACH_ERROR_RETRY_MS, ATTACH_TIMEOUT_MS, RECONNECT_DELAY_MS } from '../../src/core/constants';
import { startConnector } from '../../src/core/ide/connector';
import { createIdeHelper } from '../../src/core/ide/helper';
import { reply, RpcPeer } from '../../src/core/rpc/peer';
import { RpcError } from '../../src/core/rpc/rpcError';
import { FakeClock, FakeHost, FakeLogger, flushPromises, ID, openFields } from './fakes';
import { FakeWorkspace, MemoryTransport, transportPair } from './rpcFakes';

type Mode = 'down' | 'up' | 'refuse' | 'reject' | 'silent';

/** A backend the connector reaches: down (nothing listens), up, or answering the attach in a given way. */
function fakeBackend(clock: FakeClock) {
  const state = { mode: 'down' as Mode, connects: 0 };
  const attaches: Record<string, unknown>[] = [];
  const connections: { transport: MemoryTransport; peer: RpcPeer }[] = [];
  const connect = async (): Promise<MemoryTransport> => {
    state.connects += 1;
    if (state.mode === 'down') throw new Error('connect ENOENT');
    const [helperSide, backendSide] = transportPair();
    const peer = new RpcPeer(backendSide, clock, new FakeLogger());
    peer.onRequest('ide.attach', (params) => {
      attaches.push(params as Record<string, unknown>);
      if (state.mode === 'refuse') throw new RpcError(-32000, 'Protocol 1 is not spoken.', { kind: 'invalidArgument' });
      if (state.mode === 'reject') throw new RpcError(-32601, 'No method ide.attach.');
      if (state.mode === 'silent') return new Promise(() => undefined);
      return reply({ protocol: 1, pid: 77, build: 'test' });
    });
    connections.push({ transport: backendSide, peer });
    return helperSide;
  };
  return { state, attaches, connections, connect };
}

async function settle(): Promise<void> {
  for (let round = 0; round < 6; round += 1) await flushPromises();
}

function setup() {
  const clock = new FakeClock();
  const logger = new FakeLogger();
  const backend = fakeBackend(clock);
  const helper = createIdeHelper({
    appId: 'vscode', platform: 'linux', pid: 1, pluginVersion: '2.0.0', ideVersion: '1.149.1',
    host: new FakeHost(), workspace: new FakeWorkspace(), clock, logger: new FakeLogger(), notifyError: () => undefined,
  });
  const start = () => startConnector({ endpoint: '/data/backend/backend.sock', connect: backend.connect, clock, logger, helper });
  return { clock, logger, backend, helper, start };
}

describe('startConnector', () => {
  it('tries again every 2 s while there is no backend, logging it once', async () => {
    const { clock, logger, backend, start } = setup();
    const connector = start();
    await settle();
    assert.equal(backend.state.connects, 1);

    for (let tries = 2; tries <= 4; tries += 1) {
      clock.advance(RECONNECT_DELAY_MS - 1);
      await settle();
      assert.equal(backend.state.connects, tries - 1);
      clock.advance(1);
      await settle();
      assert.equal(backend.state.connects, tries);
    }
    assert.equal(logger.lines.filter((line) => line.includes('No Agents Toolkit backend')).length, 1);
    assert.equal(connector.state, 'connecting');
    connector.dispose();
  });

  it('attaches once the backend is there', async () => {
    const { clock, backend, start } = setup();
    const connector = start();
    await settle();
    backend.state.mode = 'up';
    clock.advance(RECONNECT_DELAY_MS);
    await settle();

    assert.equal(connector.state, 'attached');
    assert.equal(backend.attaches.length, 1);
    assert.equal(backend.attaches[0]?.protocol, 1);
    connector.dispose();
  });

  it('attaches again 2 s after the connection is lost, reporting the launches it still runs', async () => {
    const { clock, backend, start } = setup();
    backend.state.mode = 'up';
    const connector = start();
    await settle();
    const first = backend.connections[0]!;
    assert.deepEqual(await first.peer.request('ide.open', openFields(), 1000), { opened: true });

    first.transport.close();
    await settle();
    assert.equal(connector.state, 'connecting');
    clock.advance(RECONNECT_DELAY_MS);
    await settle();

    assert.equal(connector.state, 'attached');
    assert.equal(backend.attaches.length, 2);
    assert.deepEqual(backend.attaches[1]?.launches, [ID]);
    connector.dispose();
  });

  it('stops trying after the backend refused the protocol, and logs it once', async () => {
    const { clock, logger, backend, start } = setup();
    backend.state.mode = 'refuse';
    const connector = start();
    await settle();
    clock.advance(RECONNECT_DELAY_MS * 10);
    await settle();

    assert.equal(connector.state, 'refused');
    assert.equal(backend.state.connects, 1);
    assert.equal(logger.count('error'), 1);
    assert.match(logger.lines.join('\n'), /refused protocol 1/);
    connector.dispose();
  });

  it('tries again after 30 s when the backend answers the attach with another error (an older backend)', async () => {
    const { clock, backend, start } = setup();
    backend.state.mode = 'reject';
    const connector = start();
    await settle();
    clock.advance(RECONNECT_DELAY_MS);
    await settle();
    assert.equal(backend.state.connects, 1);
    clock.advance(ATTACH_ERROR_RETRY_MS - RECONNECT_DELAY_MS);
    await settle();
    assert.equal(backend.state.connects, 2);
    connector.dispose();
  });

  it('gives up on an attach that is not answered in time and tries again 2 s later', async () => {
    const { clock, backend, start } = setup();
    backend.state.mode = 'silent';
    const connector = start();
    await settle();
    clock.advance(ATTACH_TIMEOUT_MS);
    await settle();
    assert.ok(backend.connections[0]?.transport.closed, 'the unanswered connection is closed');
    clock.advance(RECONNECT_DELAY_MS);
    await settle();
    assert.equal(backend.state.connects, 2);
    connector.dispose();
  });

  it('stops for good when disposed: the connection closes and nothing is tried again', async () => {
    const { clock, backend, start } = setup();
    backend.state.mode = 'up';
    const connector = start();
    await settle();
    connector.dispose();
    await settle();
    clock.advance(RECONNECT_DELAY_MS * 5);
    await settle();

    assert.ok(backend.connections[0]?.transport.closed);
    assert.equal(backend.state.connects, 1);
    assert.equal(connector.state, 'stopped');
  });
});
