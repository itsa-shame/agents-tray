import { spawn } from 'node:child_process';
import * as crypto from 'node:crypto';
import * as path from 'node:path';
import { isWindows } from '../../helpers/paths';
import { processEnv } from '../sandbox/environment';
import type { Sandbox } from '../sandbox/sandbox';
import type { BackendClient } from '../backend/backend-client';
import type { FakeServer } from './fake-server';

/** The setup login every default fake server has (a made-up password, never a real one). */
export const SETUP_USER = 'admin';
export const SETUP_PASSWORD = 'correct horse battery';

/** A machine as `machines.list` / `machines.changed` give it (docs/protocol/types.md, Machine). */
export interface MachineInfo {
  readonly id: string;
  readonly name: string;
  readonly knownBuild?: string;
  readonly connection?: { readonly state: 'connecting' | 'connected' | 'unreachable' | 'needsUpdate'; readonly problem?: string;
    readonly build?: string };
}

/** A folder mapping's state (docs/protocol/types.md, FolderState), the fields the checks read. */
export interface FolderInfo {
  readonly machineId: string;
  readonly localFolder: string;
  readonly serverFolder: string;
  readonly activity: string;
  readonly conflicts: readonly { readonly path: string; readonly kind: string }[];
  readonly problems: readonly { readonly kind: string; readonly detail?: string }[];
}

/** A server's session in a scan (ActiveSession), the fields the checks read. */
export interface SessionInfo {
  readonly pid: number;
  readonly procStart?: number;
  readonly startedAt: string;
  readonly sessionId: string;
  readonly machineId?: string;
  readonly launch?: string;
  readonly detached?: boolean;
  readonly agent?: string;
  readonly accountId: string;
}

/**
 * Adds the fake server as a person does in Settings › Machines, through the backend's API: its host key read and trusted,
 * a new key made (ssh-keygen's stand-in), the setup login probed with its password, the server set up with the agents,
 * then its link connected. The machine as stored.
 */
export async function addMachine(backend: BackendClient, server: FakeServer, agents: readonly string[] = ['claude'],
  name = 'Build server'): Promise<MachineInfo> {
  const address = server.address;
  const port = server.port;
  const offer = await backend.call<{ fingerprint?: string; failure?: string }>('machines.hostKey', { address, port });
  if (!offer.fingerprint) throw new Error(`no host key: ${JSON.stringify(offer)}`);
  await backend.call('machines.trustHostKey', { address, port, fingerprint: offer.fingerprint });
  const key = await backend.call<{ path: string }>('machines.createKey');
  const probe = await backend.call<{ session?: string; failure?: unknown }>('machines.probe',
    { login: { address, port, user: SETUP_USER, auth: 'password', password: SETUP_PASSWORD } });
  if (!probe.session) throw new Error(`the probe opened no session: ${JSON.stringify(probe.failure)}`);
  const outcome = await backend.call<{ machine?: MachineInfo; failure?: unknown }>('machines.setUp',
    { run: newRunId(), session: probe.session, request: { name, publicKey: key.path, agents } }, 300_000);
  if (!outcome.machine) throw new Error(`setup failed: ${JSON.stringify(outcome.failure)}`);
  await waitForConnection(backend, outcome.machine.id, 'connected');
  return outcome.machine;
}

/** The first `machines.changed` (or the list now) in which the machine's link is in that state. */
export async function waitForConnection(backend: BackendClient, machineId: string,
  state: 'connected' | 'unreachable' | 'needsUpdate' | 'connecting', timeoutMs = 60_000): Promise<MachineInfo> {
  const listed = await backend.call<MachineInfo[]>('machines.list');
  const now = listed.find((machine) => machine.id === machineId);
  if (now?.connection?.state === state) return now;

  const change = await backend.waitFor<{ machines: MachineInfo[] }>('machines.changed',
    (params) => params.machines.some((machine) => machine.id === machineId && machine.connection?.state === state), timeoutMs);
  return change.machines.find((machine) => machine.id === machineId)!;
}

/** A local folder mapped to the server with the review's own defaults (the clients' answer until a folder screen exists). */
export async function mapFolder(backend: BackendClient, machineId: string, folder: string): Promise<FolderInfo> {
  const review = await backend.call<{ kind: string; folder: { ignores: string[]; crlf?: unknown } }>('folders.map',
    { machineId, folder });
  if (review.kind !== 'review') throw new Error(`folders.map without answers: ${JSON.stringify(review)}`);
  const mapped = await backend.call<{ kind: string; folder: FolderInfo }>('folders.map', {
    machineId, folder, answers: { ignores: review.folder.ignores, lineEndings: review.folder.crlf ? 'crlf' : 'none' },
  });
  if (mapped.kind !== 'mapped') throw new Error(`folders.map: ${JSON.stringify(mapped)}`);
  return mapped.folder;
}

/** The folder's state once it passes the test (`folders.list`, polled: folders.changed may come before the call). */
export async function waitForFolder(backend: BackendClient, folder: string, test: (state: FolderInfo) => boolean,
  timeoutMs = 60_000): Promise<FolderInfo> {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const state = (await backend.call<FolderInfo[]>('folders.list')).find((found) => sameFolder(found.localFolder, folder));
    if (state && test(state)) return state;
    if (Date.now() > deadline) throw new Error(`the folder did not reach the state: ${JSON.stringify(state)}`);
    await new Promise((resolve) => setTimeout(resolve, 300));
  }
}

/** The server's sessions in this computer's scan once one passes the test. */
export async function waitForServerSession(backend: BackendClient, machineId: string, test: (session: SessionInfo) => boolean,
  timeoutMs = 60_000): Promise<SessionInfo> {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const scan = await backend.call<{ sessions: SessionInfo[] }>('sessions.scan', { query: { detailed: false } });
    const found = scan.sessions.find((session) => session.machineId === machineId && test(session));
    if (found) return found;
    if (Date.now() > deadline) throw new Error(`no session of ${machineId} passed the test: ${JSON.stringify(scan.sessions)}`);
    await new Promise((resolve) => setTimeout(resolve, 500));
  }
}

/**
 * The server's CLI run through ssh as the service user, the way a person would on the server (the sandbox's ssh stand-in
 * with the tray's SSH configuration): `statusline` to feed a server subscription's limits, `versions`. Only where the
 * real server part runs (macOS, Linux); a played server has none (exit 127).
 */
export function runServerCli(sandbox: Sandbox, machineId: string, args: readonly string[],
  input = ''): Promise<{ status: number | null; stdout: string; stderr: string }> {
  const ssh = path.join(sandbox.bin, isWindows ? 'ssh.exe' : 'ssh');
  const words = ['.local/lib/agents-toolkit/current/agents-toolkit-cli', ...args].map((word) => `'${word.replace(/'/g, `'\\''`)}'`);
  const child = spawn(ssh, ['-F', path.join(sandbox.dataDir, 'ssh', 'config'), '-T', '-o', 'BatchMode=yes',
    `agents-tray-${machineId}`, '--', `exec ${words.join(' ')}`], { env: processEnv(sandbox), windowsHide: true });
  let stdout = '';
  let stderr = '';
  child.stdout.on('data', (chunk) => { stdout += String(chunk); });
  child.stderr.on('data', (chunk) => { stderr += String(chunk); });
  child.stdin.end(input);
  return new Promise((resolve) => child.on('close', (status) => resolve({ status, stdout, stderr })));
}

export function newRunId(): string {
  return `e2e-${crypto.randomBytes(6).toString('hex')}`;
}

function sameFolder(a: string, b: string): boolean {
  return process.platform === 'win32' ? a.toLowerCase() === b.toLowerCase() : a === b;
}
