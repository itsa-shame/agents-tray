import * as assert from 'assert/strict';
import { backendFolder, dataFolder } from '../../src/core/dataFolder';
import { endpointFor, pipeNameFor } from '../../src/core/endpoint';

const INSTANCE = 'C:\\Users\\user\\AppData\\Local\\AgentsTray\\backend';

describe('endpoint', () => {
  it('names the pipe as the backend does (the contract\'s test vector)', () => {
    assert.equal(pipeNameFor(INSTANCE), 'AgentsTray-d7a08559b0909364');
    assert.equal(endpointFor(INSTANCE, 'win32'), '\\\\.\\pipe\\AgentsTray-d7a08559b0909364');
  });

  it('gives every spelling of the folder one pipe: case, trailing separators, forward slashes, . and ..', () => {
    for (const spelling of [
      'c:\\users\\USER\\appdata\\local\\agentstray\\backend',
      `${INSTANCE}\\`,
      `${INSTANCE}\\\\`,
      'C:/Users/user/AppData/Local/AgentsTray/backend/',
      'C:\\Users\\user\\AppData\\Local\\AgentsTray\\x\\..\\backend',
    ]) {
      assert.equal(pipeNameFor(spelling), 'AgentsTray-d7a08559b0909364', spelling);
    }
  });

  it('upper-cases like .NET\'s ToUpperInvariant: ß stays one character', () => {
    assert.equal(pipeNameFor('C:\\Users\\straße\\AgentsTray\\backend'), pipeNameFor('C:\\USERS\\STRAßE\\AGENTSTRAY\\BACKEND'));
    assert.notEqual(pipeNameFor('C:\\Users\\straße\\AgentsTray\\backend'), pipeNameFor('C:\\Users\\strasse\\AgentsTray\\backend'));
  });

  it('uses <data>/backend/backend.sock on macOS and Linux', () => {
    assert.equal(endpointFor('/home/user/.local/share/AgentsTray/backend', 'linux'),
      '/home/user/.local/share/AgentsTray/backend/backend.sock');
    assert.equal(endpointFor('/Users/user/Library/Application Support/AgentsTray/backend', 'darwin'),
      '/Users/user/Library/Application Support/AgentsTray/backend/backend.sock');
  });

  it('follows AGENTS_TRAY_DATA to the endpoint', () => {
    const data = dataFolder({ env: { AGENTS_TRAY_DATA: 'D:\\TrayData' }, platform: 'win32', homedir: 'C:\\Users\\user' });
    assert.equal(backendFolder(data, 'win32'), 'D:\\TrayData\\backend');
    assert.equal(endpointFor(backendFolder(data, 'win32'), 'win32'), `\\\\.\\pipe\\${pipeNameFor('D:\\TrayData\\backend')}`);
    const linux = dataFolder({ env: { AGENTS_TRAY_DATA: '/tmp/tray' }, platform: 'linux', homedir: '/home/user' });
    assert.equal(endpointFor(backendFolder(linux, 'linux'), 'linux'), '/tmp/tray/backend/backend.sock');
  });

  it('finds the default Windows data folder\'s pipe: the test vector again', () => {
    const data = dataFolder({
      env: { LOCALAPPDATA: 'C:\\Users\\user\\AppData\\Local' },
      platform: 'win32',
      homedir: 'C:\\Users\\user',
    });
    assert.equal(endpointFor(backendFolder(data, 'win32'), 'win32'), '\\\\.\\pipe\\AgentsTray-d7a08559b0909364');
  });
});
