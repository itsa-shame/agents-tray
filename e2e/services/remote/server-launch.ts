import * as fs from 'node:fs';
import * as path from 'node:path';
import type { AgentHandle } from '../hub/agent-handle';
import type { Hub } from '../hub/hub';
import type { BackendClient } from '../backend/backend-client';
import type { Sandbox } from '../sandbox/sandbox';
import { workFolder } from '../sandbox/sandbox';
import type { FakeServer } from './fake-server';
import { addMachine, type FolderInfo, mapFolder, type MachineInfo, waitForFolder } from './remote-api';

/** A server set up with a folder mapped and in step: what a spec about a server's sessions starts from. */
export interface MappedServer {
  readonly machine: MachineInfo;
  readonly folder: string;
  readonly mapping: FolderInfo;
  /** The copy on this disk. */
  readonly copy: string;
}

/**
 * The fake server added through the API (Claude installed there), a project folder made (`<home>/work/<name>` with a
 * README) and mapped with the review's defaults, in step.
 */
export async function mappedServer(api: BackendClient, server: FakeServer, sandbox: Sandbox, name: string,
  folderName = 'site'): Promise<MappedServer> {
  const machine = await addMachine(api, server, ['claude'], name);
  const folder = workFolder(sandbox, folderName);
  fs.writeFileSync(path.join(folder, 'README.md'), `# ${folderName}\n`);
  await mapFolder(api, machine.id, folder);
  const mapping = await waitForFolder(api, folder, (state) => state.activity === 'inStep');
  return { machine, folder, mapping, copy: server.onDisk(mapping.serverFolder) };
}

/**
 * A new agent of the server's main subscription in a mapped folder, launched through the API as the card's New agent
 * does (the launch method's terminal runs the CLI's run, which attaches to the server's tmux): its hub handle and its
 * tmux session's launch id once it runs there.
 */
export async function launchOnServer(api: BackendClient, hub: Hub,
  mapped: MappedServer): Promise<{ agent: AgentHandle; launch: string }> {
  const before = hub.agentsOf('claude').length;
  const request = { folder: mapped.folder, accountId: 'main', agent: 'claude', signIn: false, machineId: mapped.machine.id };
  const launched = await api.call<{ kind: string; launchId?: string }>('launch.launch', { request }, 180_000);
  if (launched.kind !== 'started' || !launched.launchId) throw new Error(`the launch did not start: ${JSON.stringify(launched)}`);
  const agent = await hub.nthAgent('claude', before);
  return { agent, launch: launched.launchId };
}
