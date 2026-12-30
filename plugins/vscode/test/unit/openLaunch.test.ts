import * as assert from 'assert/strict';
import { DEFAULT_TITLE } from '../../src/core/constants';
import { openLaunch } from '../../src/core/ide/openLaunch';
import { launchParam, OpenParams, parseOpenParams } from '../../src/core/ide/params';
import { LaunchRegistry } from '../../src/core/registry';
import { RpcError } from '../../src/core/rpc/rpcError';
import { FakeTerminal, FOLDER, ID, openFields } from './fakes';

function setup(options: { fail?: Error; folders?: readonly string[] } = {}) {
  const launches = new LaunchRegistry<FakeTerminal>();
  const started: OpenParams[] = [];
  const context = {
    platform: 'linux' as const,
    launches,
    folders: () => options.folders ?? [FOLDER],
    start: (open: OpenParams) => {
      if (options.fail) throw options.fail;
      started.push(open);
      const terminal = new FakeTerminal({ name: open.title, shellPath: open.command[0], shellArgs: [], cwd: open.folder, isTransient: true });
      launches.add(open.launch, terminal);
      return terminal;
    },
  };
  return { launches, started, open: (params: unknown) => openLaunch(params, context) };
}

describe('parseOpenParams', () => {
  it('reads launch, folder, title and command', () => {
    const parsed = parseOpenParams(openFields());
    assert.ok(parsed.ok);
    assert.equal(parsed.value.launch, ID);
    assert.equal(parsed.value.title, 'Claude');
  });

  it('gives a tab without a title the default one', () => {
    const parsed = parseOpenParams(openFields({ title: undefined }));
    assert.ok(parsed.ok && parsed.value.title === DEFAULT_TITLE);
  });

  for (const [what, overrides] of [
    ['a launch that is not an id', { launch: 'ABC' }],
    ['no folder', { folder: undefined }],
    ['no command', { command: undefined }],
    ['a command that is not a list of strings', { command: ['/opt/agents-toolkit/agents-toolkit-cli', 1] }],
    ['a title that is not a string', { title: 5 }],
  ] as const) {
    it(`rejects ${what}`, () => assert.equal(parseOpenParams(openFields(overrides)).ok, false));
  }

  it('rejects parameters that are not an object', () => {
    assert.equal(parseOpenParams(undefined).ok, false);
    assert.equal(parseOpenParams([1]).ok, false);
  });

  it('reads launch for focus and close, and answers -32602 without one', () => {
    assert.equal(launchParam({ launch: ID }), ID);
    assert.throws(() => launchParam({}), (error: unknown) => error instanceof RpcError && error.code === -32602);
  });
});

describe('openLaunch', () => {
  it('opens the tab and answers opened', () => {
    const { open, started } = setup();
    assert.deepEqual(open(openFields()), { opened: true });
    assert.equal(started.length, 1);
  });

  it('answers folderNotOpen for a folder this window does not have', () => {
    const { open, started } = setup({ folders: ['/home/user/Projects/other'] });
    const result = open(openFields());
    assert.equal(result.opened, false);
    assert.equal(!result.opened && result.reason, 'folderNotOpen');
    assert.equal(started.length, 0);
  });

  it('answers refused for a command that is not the tray CLI with run, or a launch that is not an id', () => {
    const { open, started } = setup();
    for (const overrides of [{ command: ['/bin/sh', '-c', 'echo'] }, { command: ['/opt/agents-toolkit/agents-toolkit-cli', 'login'] }, { launch: 'nope' }]) {
      const result = open(openFields(overrides));
      assert.equal(!result.opened && result.reason, 'refused', JSON.stringify(overrides));
      assert.ok(!result.opened && result.message.length > 0);
    }
    assert.equal(started.length, 0);
  });

  it('answers failed with the reason when the terminal does not open', () => {
    const { open } = setup({ fail: new Error('no pty') });
    const result = open(openFields());
    assert.equal(!result.opened && result.reason, 'failed');
    assert.match(!result.opened ? result.message : '', /no pty/);
  });

  it('shows the tab of a launch already open here instead of opening a second one', () => {
    const { open, started, launches } = setup();
    open(openFields());
    assert.deepEqual(open(openFields()), { opened: true });
    assert.equal(started.length, 1);
    assert.deepEqual(launches.terminalOf(ID)?.shows, [false]);
  });
});
