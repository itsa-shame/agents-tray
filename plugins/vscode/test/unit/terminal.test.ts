import * as assert from 'assert/strict';
import { LaunchRegistry } from '../../src/core/registry';
import { createTerminalStarter, terminalSpec } from '../../src/core/terminal';
import { CLI, FakeHost, FakeTerminal, FOLDER, ID, openParams } from './fakes';

describe('terminalSpec', () => {
  it('is transient, so VS Code never persists or revives it', () => {
    assert.equal(terminalSpec(openParams()).isTransient, true);
  });

  it('takes its name from the title, its cwd from the folder', () => {
    const spec = terminalSpec(openParams({ title: 'Codex' }));
    assert.equal(spec.name, 'Codex');
    assert.equal(spec.cwd, FOLDER);
  });

  it('runs the command directly: the program as shellPath, the rest as shellArgs', () => {
    const spec = terminalSpec(openParams());
    assert.equal(spec.shellPath, CLI);
    assert.deepEqual(spec.shellArgs, ['run', '--cwd', FOLDER, '--launch', ID, '--account', 'work']);
  });
});

describe('createTerminalStarter', () => {
  it('opens the terminal, registers it under the launch id and reveals it', () => {
    const host = new FakeHost();
    const launches = new LaunchRegistry<FakeTerminal>();
    const revealed: FakeTerminal[] = [];
    const start = createTerminalStarter(host, launches, { reveal: (terminal) => revealed.push(terminal) });

    const terminal = start(openParams());

    assert.deepEqual(host.terminals, [terminal]);
    assert.equal(terminal.spec.isTransient, true);
    assert.equal(launches.terminalOf(ID), terminal);
    assert.deepEqual(revealed, [terminal]);
  });
});
