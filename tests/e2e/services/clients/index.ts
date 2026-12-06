import { linuxClient } from './linux/linux-client';
import { macosClient } from './macos/macos-client';
import type { ClientOs, ClientTarget, InstallMethodOption } from './types';
import { windowsClient } from './windows/windows-client';

const CLIENTS: Readonly<Record<ClientOs, ClientTarget>> = { windows: windowsClient, macos: macosClient, linux: linuxClient };

/** The client of the OS the tests run on: everything the specs ask about the app under test that differs per OS. */
export const CLIENT: ClientTarget =
  CLIENTS[process.platform === 'win32' ? 'windows' : process.platform === 'darwin' ? 'macos' : 'linux'];

/**
 * The Installations page's "Install with" options for an agent: its own installer (recommended), npm when the agent has
 * a package, then the OS's package manager when the client offers one.
 */
export function installMethodOptions(own: InstallMethodOption, npm: boolean, client: ClientTarget = CLIENT):
  InstallMethodOption[] {
  return [
    { value: own.value, text: `${own.text} (recommended)` },
    ...(npm ? [{ value: 'Npm', text: 'npm' }] : []),
    ...(client.osInstallMethod ? [{ value: client.osInstallMethod.value, text: client.osInstallMethod.text }] : []),
  ];
}

export { TrayClient, type JournalFilter } from './tray-client';
export type { ClientOs, ClientTarget, LaunchOptions, OsInstallMethod, TokenProtection, TrayKind } from './types';
