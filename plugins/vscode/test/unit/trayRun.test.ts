import * as assert from 'assert/strict';
import { isTrayRun } from '../../src/core/trayRun';

describe('isTrayRun', () => {
  it('accepts the CLI by an absolute path with run', () => {
    assert.ok(isTrayRun(['/opt/agents-toolkit/agents-toolkit-cli', 'run', '--launch', 'x'], 'linux'));
    assert.ok(isTrayRun(['C:\\Program Files\\AgentsToolkit\\agents-toolkit-cli.exe', 'run'], 'win32'));
    assert.ok(isTrayRun(['C:\\Program Files\\AgentsToolkit\\Agents-Toolkit-CLI.EXE', 'run'], 'win32'));
  });

  it('rejects a relative path or a bare name', () => {
    assert.equal(isTrayRun(['agents-toolkit-cli', 'run'], 'linux'), false);
    assert.equal(isTrayRun(['bin/agents-toolkit-cli', 'run'], 'linux'), false);
    assert.equal(isTrayRun(['agents-toolkit-cli.exe', 'run'], 'win32'), false);
  });

  it('rejects another program', () => {
    assert.equal(isTrayRun(['/bin/sh', 'run'], 'linux'), false);
    assert.equal(isTrayRun(['C:\\Windows\\System32\\cmd.exe', 'run'], 'win32'), false);
    assert.equal(isTrayRun(['/opt/agents-toolkit/agents-toolkit-cli.sh', 'run'], 'linux'), false);
  });

  it('rejects another verb or no verb', () => {
    assert.equal(isTrayRun(['/opt/agents-toolkit/agents-toolkit-cli', 'login'], 'linux'), false);
    assert.equal(isTrayRun(['/opt/agents-toolkit/agents-toolkit-cli', 'RUN'], 'linux'), false);
    assert.equal(isTrayRun(['/opt/agents-toolkit/agents-toolkit-cli'], 'linux'), false);
    assert.equal(isTrayRun([], 'linux'), false);
  });
});
