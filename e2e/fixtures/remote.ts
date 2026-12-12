import type { TestInfo } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { BackendClient } from '../services/backend/backend-client';
import { CLIENT } from '../services/clients';
import { FakeServer } from '../services/remote/fake-server';
import { SETUP_PASSWORD, SETUP_USER } from '../services/remote/remote-api';
import { hostGit } from '../services/remote/remote-tools';
import type { ServerScenario } from '../services/remote/server-scenario';
import { test as pagesTest } from './pages';

/** What a test with remote agents (`test.use({ remote: true })`) gets besides the harness's fixtures. */
export interface RemoteFixtures {
  /**
   * The sandbox's first fake server (`s/1`, 203.0.113.10): a setup login `admin` with a password and sudo, Ubuntu 24.04
   * x86_64 without systemd, this build's server part for the real backend (macOS, Linux), Claude Code for setup to
   * install. Change its scenario with `server.update(...)`.
   */
  server: FakeServer;
  /** The sandbox's backend started alone (no app) and connected: the API where no screen exists yet. */
  backend: BackendClient;
  /**
   * The backend the app under test started, as a second client beside it: what a spec of a screen sets up around it
   * (a machine added, a folder mapped) and checks behind it. Starts the app.
   */
  api: BackendClient;
}

/** The default scenario of a fake server of the sandbox (docs/testing/harness/remote.md). */
export function defaultScenario(cli: string, index = 1): ServerScenario {
  return {
    id: `s${index}`,
    address: `203.0.113.${9 + index}`,
    port: 22,
    logins: [{ user: SETUP_USER, password: SETUP_PASSWORD, access: 'sudoPassword' }],
    os: { id: 'ubuntu', version: '24.04', name: 'Ubuntu 24.04 LTS', machine: 'x86_64', glibc: '2.39', systemd: false },
    missingPackages: ['tmux', 'git'],
    serverPart: path.dirname(cli),
    git: hostGit(),
    agents: { claude: '2.1.2' },
    backend: 'auto',
  };
}

export const test = pagesTest.extend<RemoteFixtures>({
  server: async ({ sandbox, remote }, use, testInfo) => {
    if (!remote) throw new Error('A fake server needs test.use({ remote: true }).');
    const server = new FakeServer(sandbox, 1, defaultScenario(CLIENT.cli(sandbox.dataDir)));
    try {
      await use(server);
    } finally {
      // The server's sessions live in processes of their own, as on a real server: ended with the test.
      for (const session of server.sessions()) for (const pid of [session.programPid, session.hostPid]) endProcess(pid);
      await attachIfThere(testInfo, 'server-calls.jsonl', path.join(server.root, 'calls.jsonl'));
      await attachIfThere(testInfo, 'server-state.json', path.join(server.root, 'state.json'));
    }
  },

  backend: async ({ sandbox }, use, testInfo) => {
    const backend = await BackendClient.start(sandbox);
    try {
      await use(backend);
    } finally {
      await backend.stop();
      for (const folder of [path.join(sandbox.dataDir, 'logs'), path.join(sandbox.root, 'logs')]) {
        if (!fs.existsSync(folder)) continue;
        for (const name of fs.readdirSync(folder).filter((file) => /^(backend|cli|emulator)-/.test(file))) {
          await attachIfThere(testInfo, name, path.join(folder, name));
        }
      }
    }
  },

  api: async ({ app, sandbox }, use) => {
    // The app is up (its first state loaded): its backend listens.
    void app;
    const api = await BackendClient.attach(sandbox);
    try {
      await use(api);
    } finally {
      api.close();
    }
  },
});

async function attachIfThere(testInfo: TestInfo, name: string, file: string): Promise<void> {
  if (fs.existsSync(file)) await testInfo.attach(name, { path: file });
}

function endProcess(pid: number): void {
  if (pid <= 0) return;
  try {
    process.kill(pid);
  } catch {
    // Gone already.
  }
}
