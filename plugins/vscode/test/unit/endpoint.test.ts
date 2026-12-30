import * as assert from 'assert/strict';
import { backendFolder, dataFolder } from '../../src/core/dataFolder';
import { endpointFor, pipeNameFor } from '../../src/core/endpoint';

const INSTANCE = 'C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\backend';

describe('endpoint', () => {
  it('names the pipe as the backend does (the contract\'s test vector)', () => {
    assert.equal(pipeNameFor(INSTANCE), 'AgentsToolkit-515a30192c7c1ccc');
    assert.equal(endpointFor(INSTANCE, 'win32'), '\\\\.\\pipe\\AgentsToolkit-515a30192c7c1ccc');
  });

  it('keeps the pipe of an older version\'s data folder', () => {
    assert.equal(pipeNameFor('C:\\Users\\user\\AppData\\Local\\AgentsTray\\backend'), 'AgentsTray-d7a08559b0909364');
  });

  it('gives every spelling of the folder one pipe: case, trailing separators, forward slashes, . and ..', () => {
    for (const spelling of [
      'c:\\users\\USER\\appdata\\local\\agentstoolkit\\backend',
      `${INSTANCE}\\`,
      `${INSTANCE}\\\\`,
      'C:/Users/user/AppData/Local/AgentsToolkit/backend/',
      'C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\x\\..\\backend',
    ]) {
      assert.equal(pipeNameFor(spelling), 'AgentsToolkit-515a30192c7c1ccc', spelling);
    }
  });

  it('upper-cases like .NET\'s ToUpperInvariant: ß stays one character', () => {
    assert.equal(pipeNameFor('C:\\Users\\straße\\AgentsToolkit\\backend'), pipeNameFor('C:\\USERS\\STRAßE\\AGENTSTOOLKIT\\BACKEND'));
    assert.notEqual(pipeNameFor('C:\\Users\\straße\\AgentsToolkit\\backend'), pipeNameFor('C:\\Users\\strasse\\AgentsToolkit\\backend'));
  });

  it('uses <data>/backend/backend.sock on macOS and Linux', () => {
    assert.equal(endpointFor('/home/user/.local/share/AgentsToolkit/backend', 'linux'),
      '/home/user/.local/share/AgentsToolkit/backend/backend.sock');
    assert.equal(endpointFor('/Users/user/Library/Application Support/AgentsToolkit/backend', 'darwin'),
      '/Users/user/Library/Application Support/AgentsToolkit/backend/backend.sock');
  });

  it('follows AGENTS_TOOLKIT_DATA to the endpoint', () => {
    const data = dataFolder({ env: { AGENTS_TOOLKIT_DATA: 'D:\\TrayData' }, platform: 'win32', homedir: 'C:\\Users\\user' });
    assert.equal(backendFolder(data, 'win32'), 'D:\\TrayData\\backend');
    assert.equal(endpointFor(backendFolder(data, 'win32'), 'win32'), `\\\\.\\pipe\\${pipeNameFor('D:\\TrayData\\backend')}`);
    const linux = dataFolder({ env: { AGENTS_TOOLKIT_DATA: '/tmp/tray' }, platform: 'linux', homedir: '/home/user' });
    assert.equal(endpointFor(backendFolder(linux, 'linux'), 'linux'), '/tmp/tray/backend/backend.sock');
  });

  it('finds the default Windows data folder\'s pipe: the test vector again', () => {
    const data = dataFolder({
      env: { LOCALAPPDATA: 'C:\\Users\\user\\AppData\\Local' },
      platform: 'win32',
      homedir: 'C:\\Users\\user',
    });
    assert.equal(endpointFor(backendFolder(data, 'win32'), 'win32'), '\\\\.\\pipe\\AgentsToolkit-515a30192c7c1ccc');
  });
});
