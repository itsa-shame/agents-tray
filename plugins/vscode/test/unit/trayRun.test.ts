import * as assert from 'assert/strict';
import { isTrayRun } from '../../src/core/trayRun';

describe('isTrayRun', () => {
  it('accepts the CLI by an absolute path with run', () => {
    assert.ok(isTrayRun(['/opt/traika/traika-cli', 'run', '--launch', 'x'], 'linux'));
    assert.ok(isTrayRun(['C:\\Program Files\\Traika\\traika-cli.exe', 'run'], 'win32'));
    assert.ok(isTrayRun(['C:\\Program Files\\Traika\\Traika-CLI.EXE', 'run'], 'win32'));
  });

  it('rejects a relative path or a bare name', () => {
    assert.equal(isTrayRun(['traika-cli', 'run'], 'linux'), false);
    assert.equal(isTrayRun(['bin/traika-cli', 'run'], 'linux'), false);
    assert.equal(isTrayRun(['traika-cli.exe', 'run'], 'win32'), false);
  });

  it('rejects another program', () => {
    assert.equal(isTrayRun(['/bin/sh', 'run'], 'linux'), false);
    assert.equal(isTrayRun(['C:\\Windows\\System32\\cmd.exe', 'run'], 'win32'), false);
    assert.equal(isTrayRun(['/opt/traika/traika-cli.sh', 'run'], 'linux'), false);
  });

  it('rejects another verb or no verb', () => {
    assert.equal(isTrayRun(['/opt/traika/traika-cli', 'login'], 'linux'), false);
    assert.equal(isTrayRun(['/opt/traika/traika-cli', 'RUN'], 'linux'), false);
    assert.equal(isTrayRun(['/opt/traika/traika-cli'], 'linux'), false);
    assert.equal(isTrayRun([], 'linux'), false);
  });
});
