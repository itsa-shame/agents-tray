import { spawnSync } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { harness } from '../../helpers/cases';
import { isWindows } from '../../helpers/paths';
import { workFolder } from '../../services/sandbox/sandbox';
import { claudeStatusLine } from '../../data/claude';
import {
  addMachine, type FolderInfo, mapFolder, runServerCli, type SessionInfo, waitForConnection, waitForFolder,
  waitForServerSession,
} from '../../services/remote/remote-api';
import { hostGit } from '../../services/remote/remote-tools';

/**
 * The remote stand-ins end to end without a screen (docs/testing/harness/remote.md): the sandbox's backend driven
 * through its API against a fake server — the real ssh, setup, link, launch, runner and folder code of the backend and
 * the CLI, the server played by the stand-ins (and on macOS and Linux served by the real server-mode backend). The
 * clients' screens for remote agents come with their own specs.
 */
test.use({ remote: true });

/** The server's backend is played on Windows, real elsewhere (ServerBackends). */
const played = isWindows;

test('a machine is added against the stand-in server: host key, probe, setUp, connected',
  harness('remote: setup through the backend API'), async ({ backend, server, sandbox }) => {
    const machine = await addMachine(backend, server);

    expect(machine.knownBuild).toBeTruthy();
    const state = server.state();
    expect(state.record).toMatchObject({ state: 'installed', build: machine.knownBuild, userCreated: true });
    expect(state.serviceUser).toBe(true);
    expect(state.agents?.claude).toBe('2.1.2');
    const steps = server.calls('ssh', 'step').map((call) => call.step);
    expect(steps).toEqual(expect.arrayContaining(['probe', 'rootCheck', 'prepare', 'packages', 'serviceUser', 'linger', 'helper',
      'agent', 'record']));
    expect(server.calls('ssh', 'relay').length).toBeGreaterThan(0);
    const knownHosts = fs.readFileSync(path.join(sandbox.dataDir, 'ssh', 'known_hosts'), 'utf8');
    expect(knownHosts).toContain(server.address);
  });

test('an agent launched on the server runs in its tmux, detaches, attaches again and stops; its usage reaches the scan',
  harness('remote: launch, detach, attach, stop through the backend API'), async ({ backend, server, sandbox, hub }) => {
    const machine = await addMachine(backend, server);
    const folder = workFolder(sandbox, 'site');
    fs.writeFileSync(path.join(folder, 'README.md'), '# site\n');
    const request = { folder, accountId: 'main', agent: 'claude', signIn: false, machineId: machine.id };

    const first = await backend.call<{ kind: string }>('launch.launch', { request });
    expect(first.kind).toBe('folderNotMapped');
    await mapFolder(backend, machine.id, folder);
    const launched = await backend.call<{ kind: string; launchId?: string }>('launch.launch', { request }, 180_000);
    expect(launched.kind).toBe('started');
    const launch = launched.launchId!;

    await hub.waitForAgent('claude');
    const session = await waitForServerSession(backend, machine.id, (found: SessionInfo) => found.launch === launch);
    expect(session.detached ?? false).toBe(false);
    expect(server.sessions().map((found) => found.name)).toContain(launch);

    await test.step('usage of the server\'s subscription', async () => {
      // Claude on the server pipes its state to the server's CLI, which records it for the server's backend; a played
      // backend reports the scenario's usage instead.
      if (played) server.update({ usage: { main: { fiveHour: 42, weekly: 17 } } });
      else {
        const fed = await runServerCli(sandbox, machine.id, ['statusline'],
          claudeStatusLine({ used: 42, resetsIn: 3 * 3600 }, { used: 17, resetsIn: 4 * 86_400 }));
        expect(fed.status, fed.stderr).toBe(0);
      }
      await expect.poll(async () => {
        const scan = await backend.call<{ usage: Record<string, { windows?: unknown[] }> }>('sessions.scan',
          { query: { detailed: false } });
        return Object.keys(scan.usage);
      }, { timeout: 30_000 }).toContain(`${machine.id}/main`);
    });

    await test.step('detached when its terminal goes, the agent alive', async () => {
      server.detach(launch);
      await waitForServerSession(backend, machine.id, (found) => found.launch === launch && found.detached === true);
      expect(server.sessions().map((found) => found.name)).toContain(launch);
    });

    await test.step('attached again: a terminal joins the same session', async () => {
      const attached = await backend.call<{ kind: string }>('sessions.attach', { machineId: machine.id, pid: session.pid });
      expect(attached.kind).toBe('started');
      await waitForServerSession(backend, machine.id, (found) => found.launch === launch && !found.detached);
      await expect.poll(() => server.clients(launch).length, { timeout: 30_000 }).toBeGreaterThan(0);
    });

    await test.step('stopped from here: the session and its terminal end', async () => {
      const stopped = await backend.call<{ kind: string }>('sessions.stop', {
        stop: { pid: session.pid, procStart: session.procStart, startedAt: session.startedAt, sessionId: session.sessionId,
          machineId: machine.id },
      });
      expect(stopped.kind).toBe('stopped');
      await expect.poll(() => server.sessions().length, { timeout: 30_000 }).toBe(0);
    });
  });

test('a folder is mapped, kept in step both ways, a conflict is shown and resolved',
  harness('remote: folders through the backend API and the Mutagen stand-in'), async ({ backend, server, sandbox }) => {
    const machine = await addMachine(backend, server);
    const folder = workFolder(sandbox, 'notes');
    fs.writeFileSync(path.join(folder, 'a.txt'), 'from here\n');

    const mapped = await mapFolder(backend, machine.id, folder);
    const state = await waitForFolder(backend, folder, (found: FolderInfo) => found.activity === 'inStep');
    const copy = server.onDisk(state.serverFolder);
    expect(mapped.serverFolder).toBe(state.serverFolder);
    await expect.poll(() => read(path.join(copy, 'a.txt')), { timeout: 30_000 }).toBe('from here\n');

    fs.writeFileSync(path.join(copy, 'b.txt'), 'from there\n');
    await expect.poll(() => read(path.join(folder, 'b.txt')), { timeout: 30_000 }).toBe('from there\n');

    server.update({ holdSync: true });
    fs.writeFileSync(path.join(folder, 'a.txt'), 'edited here\n');
    fs.writeFileSync(path.join(copy, 'a.txt'), 'edited there\n');
    server.update({ holdSync: false });
    const conflicted = await waitForFolder(backend, folder, (found) => found.conflicts.length > 0);
    expect(conflicted.conflicts[0]).toMatchObject({ path: 'a.txt', kind: 'bothChanged' });

    await backend.call('folders.resolve', { machineId: machine.id, folder, resolution: { keep: 'local', path: 'a.txt' } });
    await waitForFolder(backend, folder, (found) => found.conflicts.length === 0 && found.activity === 'inStep');
    await expect.poll(() => read(path.join(copy, 'a.txt')), { timeout: 30_000 }).toBe('edited here\n');
    expect(server.calls('mutagen', 'create').length).toBe(1);
  });

test('a repository\'s history is exchanged both ways through git over the stand-in ssh',
  harness('remote: the history exchange through the backend API'), async ({ backend, server, sandbox }) => {
    const machine = await addMachine(backend, server);
    const folder = workFolder(sandbox, 'repo');
    git(folder, 'init', '-q', '-b', 'main');
    fs.writeFileSync(path.join(folder, 'one.txt'), 'one\n');
    git(folder, 'add', '.');
    git(folder, 'commit', '-q', '-m', 'one');

    await mapFolder(backend, machine.id, folder);
    const state = await waitForFolder(backend, folder, (found) => found.activity === 'inStep');
    const copy = server.onDisk(state.serverFolder);
    await expect.poll(() => tryGit(copy, 'rev-parse', 'HEAD'), { timeout: 60_000 }).toBe(git(folder, 'rev-parse', 'HEAD'));

    fs.writeFileSync(path.join(copy, 'two.txt'), 'two\n');
    git(copy, 'add', 'two.txt');
    git(copy, 'commit', '-q', '-m', 'two');
    await backend.call('folders.exchange', { machineId: machine.id, folder });
    await expect.poll(() => git(folder, 'log', '-1', '--format=%s'), { timeout: 60_000 }).toBe('two');
    expect(server.calls('ssh', 'git').map((call) => call.command)).toEqual(expect.arrayContaining(['receive-pack']));
  });

test('a connection cut and restored: the link goes unreachable and comes back',
  harness('remote: a cut connection through the backend API'), async ({ backend, server }) => {
    const machine = await addMachine(backend, server);

    server.cut();
    const lost = await waitForConnection(backend, machine.id, 'unreachable', 90_000);
    expect(lost.connection?.problem).toBeTruthy();
    server.restore();
    await waitForConnection(backend, machine.id, 'connected', 120_000);
  });

test('a server of another build asks for an update',
  harness('remote: needs update through the backend API'), async ({ backend, server }) => {
    const machine = await addMachine(backend, server);

    server.update({ build: '0.9.0+0000000' });
    server.cut();
    await waitForConnection(backend, machine.id, 'unreachable', 90_000);
    server.restore();
    const outdated = await waitForConnection(backend, machine.id, 'needsUpdate', 120_000);
    expect(outdated.connection?.build).toBe('0.9.0+0000000');
  });

function read(file: string): string | null {
  return fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : null;
}

/** git in a folder with a made-up identity; its output, trimmed (throws when it fails). */
function git(folder: string, ...args: string[]): string {
  const result = spawnSync(hostGit(), args, { cwd: folder, encoding: 'utf8', env: { ...process.env, ...IDENTITY } });
  if (result.status !== 0) throw new Error(`git ${args.join(' ')}: ${result.stderr}`);
  return result.stdout.trim();
}

function tryGit(folder: string, ...args: string[]): string | null {
  try {
    return git(folder, ...args);
  } catch {
    return null;
  }
}

const IDENTITY = {
  GIT_AUTHOR_NAME: 'Test User', GIT_AUTHOR_EMAIL: 'user@example.invalid',
  GIT_COMMITTER_NAME: 'Test User', GIT_COMMITTER_EMAIL: 'user@example.invalid',
  GIT_CONFIG_GLOBAL: path.join(__dirname, 'no-such-gitconfig'), GIT_CONFIG_NOSYSTEM: '1',
};
