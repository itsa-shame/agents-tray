import * as path from 'node:path';
import { copyExecutable } from '../../../helpers/files';
import type { AgentName } from '../../agents/agent-spec';
import type { Sandbox } from '../../sandbox/sandbox';
import { shellScriptCommand } from '../install-scripts';
import { harnessBuild, testBuildExecutable } from '../test-build';
import { TrayClient } from '../tray-client';
import type { ClientTarget, DataFolders, LaunchOptions } from '../types';

/**
 * The macOS client (frontend/macos: Swift, AppKit and SwiftUI): its icon in the menu bar with the card as a panel under
 * it, settings and history in windows of their own, Terminal through AppleScript (`osascript`), the Keychain
 * (`security`) for the token key, Homebrew after npm. The app bundle carries its CLI as a helper it installs into
 * `<data>/bin` (and the backend beside it); the test bundle has neither, so the harness publishes the test builds of
 * both and puts them there first.
 */
export const macosClient: ClientTarget = {
  os: 'macos',
  head: 'frontend/macos (Swift)',
  tray: 'menu-bar',
  globalHotkeys: false,
  settingsPages: [
    'Appearance', 'Language', 'Tiles', 'System',
    'Agents', 'Subscriptions', 'Versions', 'Configurations', 'Machines', 'FolderSync', 'Mutagen',
    'Launch', 'Method', 'Folders',
    'History',
  ],
  tokenProtection: 'aes-gcm-keyring',
  osInstallMethod: { value: 'Homebrew', text: 'Homebrew', tool: 'brew' },
  knownIssues: {},
  // The client starts both by absolute path; sandbox.json maps those paths to the stand-ins.
  shellTools: {
    names: ['osascript', 'security'],
    absolute: { '/usr/bin/osascript': 'osascript', '/usr/bin/security': 'security' },
  },

  executable: () => testBuildExecutable('e2e', '.build', 'macos', 'Agents Tray.app', 'Contents', 'MacOS', 'agents-tray'),
  cli: (dataDir: string) => path.join(dataDir, 'bin', 'agents-tray-cli'),
  dataFolder: (folders: DataFolders) => path.join(folders.home, 'Library', 'Application Support', 'AgentsTray'),
  prepare: (sandbox: Sandbox) => {
    copyExecutable(harnessBuild('cli', 'agents-tray-cli'), macosClient.cli(sandbox.dataDir));
    copyExecutable(harnessBuild('backend', 'agents-tray-backend'),
      path.join(path.dirname(macosClient.cli(sandbox.dataDir)), 'agents-tray-backend'));
    copyExecutable(harnessBuild('server', 'agents-tray-server'),
      path.join(path.dirname(macosClient.cli(sandbox.dataDir)), 'agents-tray-server'));
  },
  launch: (sandbox: Sandbox, options: LaunchOptions) => TrayClient.launch(macosClient, sandbox, options),
  runArguments: (_folder: string, ...rest: string[]) => ['run', ...rest],
  installScriptCommand: (hubUrl: string, agent: AgentName) => shellScriptCommand(hubUrl, agent),
};
