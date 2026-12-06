import { test as base, type TestInfo } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { type AgentName, type AgentSpec, installAgents, toolsFor } from './agents';
import { TrayApp } from './app';
import { Hub } from './hub';
import { installSources } from '../hub/sources';
import { sandboxEmulatorExecutable } from './paths';
import { createSandbox, removeRunFolder, type Sandbox } from './sandbox';
import { installTools, type ToolName } from './tools';

interface Options {
  /**
   * Agents installed into the sandbox before the app starts: `test.use({ agents: ['claude'] })`, or how and which
   * version: `'codex:npm@0.171.0'` (lib/agents.ts).
   */
  agents: AgentSpec[];
  /** Package managers the sandbox has besides those the agents' installs need (`['npm', 'winget']`). */
  tools: ToolName[];
  /** Installed agents left signed out: Codex without auth.json, agy without its login (`['codex']`). */
  signedOut: AgentName[];
}

interface Fixtures {
  hub: Hub;
  sandbox: Sandbox;
  app: TrayApp;
}

/**
 * Each test gets its own hub, a fresh sandbox that reaches it (with the tools and agents the test asks for), and the
 * test build started in it with a connected engine. After the test the app is quit, the emulators are ended, and the
 * journal, the hub's records, logs and output are attached; on failure the window trees, the data folder and the
 * stand-ins' logs are kept too.
 */
export const test = base.extend<Fixtures & Options>({
  agents: [[], { option: true }],
  tools: [[], { option: true }],
  signedOut: [[], { option: true }],

  // eslint-disable-next-line no-empty-pattern
  hub: async ({}, use, testInfo) => {
    const hub = await Hub.start(sandboxEmulatorExecutable);
    for (const route of installSources(() => hub.backends, hub.builds, hub.url)) hub.addRoute(route);
    try {
      await use(hub);
    } finally {
      await hub.stop();
      const file = testInfo.outputPath('engine', 'sink.jsonl');
      fs.mkdirSync(path.dirname(file), { recursive: true });
      hub.save(file);
      await testInfo.attach('sink.jsonl', { path: file });
    }
  },

  sandbox: async ({ hub, agents, tools, signedOut }, use) => {
    const sandbox = createSandbox({ hubUrl: hub.url, tools: [...tools, ...toolsFor(agents)] });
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
    const app = await TrayApp.launch(sandbox, { artifactsDir });
    try {
      await use(app);
    } finally {
      const failed = testInfo.status !== testInfo.expectedStatus;
      if (failed) await saveTrees(app, artifactsDir);
      await app.stop();
      await attachArtifacts(testInfo, sandbox, artifactsDir, failed);
    }
  },
});

export { expect } from '@playwright/test';

async function saveTrees(app: TrayApp, artifactsDir: string): Promise<void> {
  try {
    const trees = await app.client.call('tree', { hidden: false });
    fs.writeFileSync(path.join(artifactsDir, 'trees.json'), JSON.stringify(trees, null, 2));
  } catch {
    // The app may be gone already; the journal and logs still tell what happened.
  }
}

async function attachArtifacts(testInfo: TestInfo, sandbox: Sandbox, artifactsDir: string,
  failed: boolean): Promise<void> {
  for (const name of ['ui-actions.jsonl', 'app-output.log', 'trees.json']) {
    const file = path.join(artifactsDir, name);
    if (fs.existsSync(file)) await testInfo.attach(name, { path: file });
  }

  const logs = path.join(sandbox.dataDir, 'logs');
  if (fs.existsSync(logs)) {
    for (const name of fs.readdirSync(logs)) await testInfo.attach(`logs/${name}`, { path: path.join(logs, name) });
  }

  if (failed && fs.existsSync(sandbox.dataDir)) {
    fs.cpSync(sandbox.dataDir, path.join(artifactsDir, 'data'), { recursive: true });
  }

  // The stand-ins' logs (src/AgentsTray.Sandbox, EmulatorLogging): what each played program printed, and their own
  // trace (the hub, the steps and their failures). Read, not copied: an agent still running holds its file open.
  const emulatorLogs = path.join(path.dirname(sandbox.file), 'logs');
  if (failed && fs.existsSync(emulatorLogs)) {
    for (const name of fs.readdirSync(emulatorLogs)) {
      await testInfo.attach(`emulator-logs/${name}`,
        { body: fs.readFileSync(path.join(emulatorLogs, name)), contentType: 'text/plain' });
    }
  }
}
