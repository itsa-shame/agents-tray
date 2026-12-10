import * as assert from 'assert/strict';
import { createIdeHelper } from '../../src/core/ide/helper';
import { RpcPeer } from '../../src/core/rpc/peer';
import { FakeClock, FakeHost, FakeLogger, flushPromises, FOLDER, ID, OTHER_ID, openFields } from './fakes';
import { FakeWorkspace, rpcFailure, transportPair } from './rpcFakes';

function setup() {
  const clock = new FakeClock();
  const host = new FakeHost();
  const workspace = new FakeWorkspace();
  const errors: string[] = [];
  const helper = createIdeHelper({
    appId: 'vscode',
    platform: 'linux',
    pid: 4242,
    pluginVersion: '2.0.0',
    ideVersion: '1.149.1',
    host,
    workspace,
    clock,
    logger: new FakeLogger(),
    notifyError: (message) => errors.push(message),
  });
  const [helperSide, backendSide] = transportPair();
  const peer = new RpcPeer(helperSide, clock, new FakeLogger());
  helper.configure(peer);
  const backend = new RpcPeer(backendSide, clock, new FakeLogger());
  const notifications: { method: string; params: unknown }[] = [];
  for (const method of ['ide.folders', 'ide.tabClosed']) {
    backend.onNotification(method, (params) => notifications.push({ method, params }));
  }
  const ask = (method: string, params: unknown) => backend.request(method, params, 1000);
  return { clock, host, workspace, errors, helper, peer, helperSide, backend, notifications, ask };
}

describe('the helper (ide.* over JSON-RPC)', () => {
  it('attaches with its protocol, app, pid, versions, folders and the launches it runs', async () => {
    const { helper, ask } = setup();
    assert.deepEqual(helper.attachParams(), {
      protocol: 1, app: 'vscode', pid: 4242, plugin: '2.0.0', ide: '1.149.1', folders: [FOLDER], launches: [],
    });
    await ask('ide.open', openFields());
    assert.deepEqual(helper.attachParams().launches, [ID]);
  });

  it('ide.open opens a transient tab, shown, and answers opened', async () => {
    const { host, ask } = setup();
    assert.deepEqual(await ask('ide.open', openFields()), { opened: true });
    const [terminal] = host.terminals;
    assert.equal(terminal?.spec.isTransient, true);
    assert.equal(terminal?.spec.name, 'Claude');
    assert.deepEqual(terminal?.shows.slice(0, 1), [false]);
  });

  it('ide.open answers folderNotOpen quietly, refused and failed with an error shown to the user', async () => {
    const { host, errors, ask } = setup();
    const notOpen = await ask('ide.open', openFields({ folder: '/home/user/elsewhere' })) as { reason: string };
    assert.equal(notOpen.reason, 'folderNotOpen');
    assert.equal(errors.length, 0);

    const refused = await ask('ide.open', openFields({ command: ['/bin/sh'] })) as { reason: string };
    assert.equal(refused.reason, 'refused');

    host.failCreate = new Error('no pty');
    const failed = await ask('ide.open', openFields()) as { reason: string; message: string };
    assert.equal(failed.reason, 'failed');
    assert.match(failed.message, /no pty/);
    assert.equal(errors.length, 2);
  });

  it('ide.focus shows the tab of its launch, and answers false for another', async () => {
    const { host, ask } = setup();
    await ask('ide.open', openFields());
    const [terminal] = host.terminals;
    const before = terminal?.shows.length ?? 0;

    assert.deepEqual(await ask('ide.focus', { launch: ID }), { shown: true });
    assert.equal(terminal?.shows.length, before + 1);
    assert.deepEqual(await ask('ide.focus', { launch: OTHER_ID }), { shown: false });
    assert.equal((await rpcFailure(ask('ide.focus', {}))).code, -32602);
  });

  it('ide.close answers closing first, then disposes the tab, then closes the window', async () => {
    const { host, helperSide, ask } = setup();
    await ask('ide.open', openFields());
    const answered = () => helperSide.messages().some((message) =>
      (message.result as { closing?: boolean } | undefined)?.closing === true);
    const add = host.log.add.bind(host.log);
    host.log.add = (entry) => add(`${entry} ${answered() ? 'after' : 'before'} the answer`);

    assert.deepEqual(await ask('ide.close', { launch: ID }), { closing: true });
    await flushPromises();

    assert.deepEqual(host.log.entries, ['dispose:Claude after the answer', 'closeWindow after the answer']);
  });

  it('ide.close answers false for a launch it does not run and closes nothing', async () => {
    const { host, ask } = setup();
    assert.deepEqual(await ask('ide.close', { launch: OTHER_ID }), { closing: false });
    await flushPromises();
    assert.deepEqual(host.log.entries, []);
  });

  it('runs the close command once while it runs, for two ide.close at once', async () => {
    const { host, ask } = setup();
    await ask('ide.open', openFields());
    await ask('ide.open', openFields({ launch: OTHER_ID, title: 'Codex' }));

    await Promise.all([ask('ide.close', { launch: ID }), ask('ide.close', { launch: OTHER_ID })]);
    await flushPromises();

    assert.equal(host.closeCalls.length, 1);
    assert.deepEqual(host.log.entries.filter((entry) => entry.startsWith('dispose')), ['dispose:Claude', 'dispose:Codex']);
  });

  it('reports folder changes and closed tabs once attached, and nothing before', async () => {
    const { host, workspace, helper, peer, notifications, ask } = setup();
    await ask('ide.open', openFields());
    workspace.set([FOLDER, '/home/user/Projects/api']);
    await flushPromises();
    assert.deepEqual(notifications, []);

    helper.attached(peer, helper.attachParams());
    workspace.set(['/home/user/Projects/api']);
    const [terminal] = host.terminals;
    host.close(terminal!);
    await flushPromises();

    assert.deepEqual(notifications, [
      { method: 'ide.folders', params: { folders: ['/home/user/Projects/api'] } },
      { method: 'ide.tabClosed', params: { launch: ID } },
    ]);
    assert.deepEqual(helper.attachParams().launches, []);
  });

  it('reports at once what changed while the attach was on its way', async () => {
    const { host, workspace, helper, peer, notifications, ask } = setup();
    await ask('ide.open', openFields());
    const sent = helper.attachParams();
    workspace.set(['/home/user/Projects/api']);
    host.close(host.terminals[0]!);

    helper.attached(peer, sent);
    await flushPromises();

    assert.deepEqual(notifications, [
      { method: 'ide.folders', params: { folders: ['/home/user/Projects/api'] } },
      { method: 'ide.tabClosed', params: { launch: ID } },
    ]);
  });
});
