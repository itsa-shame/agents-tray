import { test as base } from '@playwright/test';
import { sandboxEmulatorExecutable } from '../helpers/paths';
import { type AgentName, type AgentSpec, toolsFor } from '../services/agents/agent-spec';
import { installAgents } from '../services/agents/installer';
import { CLIENT, type TrayClient } from '../services/clients';
import { Hub } from '../services/hub/hub';
import { installSources } from '../services/hub/net/sources';
import { createSandbox, removeRunFolder, type Sandbox } from '../services/sandbox/sandbox';
import { installTools, type ToolName } from '../services/sandbox/tools';
import { installMemoryStore } from '../services/memory/memory-tools';
import { installRemoteTools } from '../services/remote/remote-tools';
import { attachAppArtifacts, saveHubRecords, saveTrees } from './artifacts';

/** What a test sets with `test.use(...)`. */
export interface HarnessOptions {
  /**
   * Agents installed into the sandbox before the app starts: `test.use({ agents: ['claude'] })`, or how and which
   * version: `'codex:npm@0.171.0'` (services/agents/agent-spec.ts).
   */
  agents: AgentSpec[];
  /** Package managers the sandbox has besides those the agents' installs need (`['npm', 'winget']`). */
  tools: ToolName[];
  /** Installed agents left signed out: Codex without auth.json, agy without its login (`['codex']`). */
  signedOut: AgentName[];
  /** Remote agents' stand-ins in the sandbox (ssh, ssh-keygen, Mutagen, the server part's archives): `test.use({ remote: true })`. */
  remote: boolean;
  /**
   * The shared memory's store in the sandbox as the installed pinned build (a stand-in): `test.use({ memoryStore: true })`.
   * Without it enabling shared memory tries the download, which the sandbox blocks.
   */
  memoryStore: boolean;
}

export interface HarnessFixtures {
  /** The test's own hub: the emulators' control channel, the stand-ins' sink, the copy of the internet. */
  hub: Hub;
  /** A fresh sandbox that reaches the hub, with the tools and agents the test asked for. */
  sandbox: Sandbox;
  /** This OS's client (CLIENT): its test build started in the sandbox, with a connected engine. */
  app: TrayClient;
}

/**
 * Each test gets its own hub, a fresh sandbox that reaches it (with the tools and agents the test asks for), and the
 * test build started in it with a connected engine. After the test the app is quit, the emulators are ended, and the
 * journal, the hub's records, logs and output are attached; on failure the window trees, the data folder and the
 * stand-ins' logs are kept too.
 */
export const harnessTest = base.extend<HarnessFixtures & HarnessOptions>({
  agents: [[], { option: true }],
  tools: [[], { option: true }],
  signedOut: [[], { option: true }],
  remote: [false, { option: true }],
  memoryStore: [false, { option: true }],

  // eslint-disable-next-line no-empty-pattern
  hub: async ({}, use, testInfo) => {
    const hub = await Hub.start(sandboxEmulatorExecutable);
    for (const route of installSources(() => hub.backends, hub.builds, hub.url)) hub.addRoute(route);
    try {
      await use(hub);
    } finally {
      await hub.stop();
      await saveHubRecords(testInfo, hub);
    }
  },

  sandbox: async ({ hub, agents, tools, signedOut, remote, memoryStore }, use) => {
    const sandbox = createSandbox({ hubUrl: hub.url, tools: [...tools, ...toolsFor(agents)], remote });
    CLIENT.prepare(sandbox);
    if (remote) installRemoteTools(sandbox);
    if (memoryStore) installMemoryStore(sandbox.dataDir);
    installTools(sandbox);
    await installAgents(sandbox, hub, agents, signedOut);
    try {
      await use(sandbox);
    } finally {
      // The app's teardown has copied what a failure needs (journal, logs, data folder) into the test's results. The
      // agents still running end first: one in a project folder of the sandbox keeps it from being removed.
      hub.endAgents();
      removeRunFolder(sandbox.root);
    }
  },

  app: async ({ sandbox }, use, testInfo) => {
    const artifactsDir = testInfo.outputPath('engine');
    const app = await CLIENT.launch(sandbox, { artifactsDir });
    try {
      await use(app);
    } finally {
      const failed = testInfo.status !== testInfo.expectedStatus;
      if (failed) await saveTrees(app, artifactsDir);
      await app.stop();
      await attachAppArtifacts(testInfo, sandbox, artifactsDir, failed);
    }
  },
});
