import * as assert from 'assert/strict';
import { appIdFor } from '../../src/core/appIds';
import { backendFolder, dataFolder } from '../../src/core/dataFolder';

describe('dataFolder', () => {
  it('takes AGENTS_TOOLKIT_DATA first, on every OS', () => {
    for (const platform of ['win32', 'darwin', 'linux'] as const) {
      const env = { AGENTS_TOOLKIT_DATA: '/tmp/tray-data', LOCALAPPDATA: 'C:\\x', XDG_DATA_HOME: '/x' };
      assert.equal(dataFolder({ env, platform, homedir: '/home/user' }), '/tmp/tray-data');
    }
  });

  it('ignores an empty AGENTS_TOOLKIT_DATA', () => {
    const env = { AGENTS_TOOLKIT_DATA: '', LOCALAPPDATA: 'C:\\Users\\user\\AppData\\Local' };
    assert.equal(dataFolder({ env, platform: 'win32', homedir: 'C:\\Users\\user' }),
      'C:\\Users\\user\\AppData\\Local\\AgentsToolkit');
  });

  it('uses %LOCALAPPDATA% on Windows, else the profile\'s AppData\\Local', () => {
    assert.equal(
      dataFolder({ env: { LOCALAPPDATA: 'D:\\Local' }, platform: 'win32', homedir: 'C:\\Users\\user' }),
      'D:\\Local\\AgentsToolkit');
    assert.equal(dataFolder({ env: {}, platform: 'win32', homedir: 'C:\\Users\\user' }),
      'C:\\Users\\user\\AppData\\Local\\AgentsToolkit');
  });

  it('uses Application Support on macOS', () => {
    assert.equal(dataFolder({ env: { XDG_DATA_HOME: '/x' }, platform: 'darwin', homedir: '/Users/user' }),
      '/Users/user/Library/Application Support/AgentsToolkit');
  });

  it('uses an absolute XDG_DATA_HOME on Linux, else ~/.local/share', () => {
    assert.equal(dataFolder({ env: { XDG_DATA_HOME: '/data/xdg' }, platform: 'linux', homedir: '/home/user' }),
      '/data/xdg/AgentsToolkit');
    assert.equal(dataFolder({ env: { XDG_DATA_HOME: 'relative/xdg' }, platform: 'linux', homedir: '/home/user' }),
      '/home/user/.local/share/AgentsToolkit');
    assert.equal(dataFolder({ env: {}, platform: 'freebsd', homedir: '/home/user' }),
      '/home/user/.local/share/AgentsToolkit');
  });

  it('puts the backend\'s instance folder under <data>/backend', () => {
    assert.equal(backendFolder('/home/user/.local/share/AgentsToolkit', 'linux'), '/home/user/.local/share/AgentsToolkit/backend');
    assert.equal(backendFolder('C:\\Users\\user\\AppData\\Local\\AgentsToolkit', 'win32'),
      'C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\backend');
  });
});

describe('appIdFor', () => {
  it('maps each VS Code build to its launch method code', () => {
    assert.equal(appIdFor('Visual Studio Code'), 'vscode');
    assert.equal(appIdFor('Visual Studio Code - Insiders'), 'vscode-insiders');
    assert.equal(appIdFor('VSCodium'), 'vscodium');
    assert.equal(appIdFor('Cursor'), 'cursor');
  });

  it('knows no other build', () => {
    assert.equal(appIdFor('Windsurf'), undefined);
    assert.equal(appIdFor('visual studio code'), undefined);
  });
});
