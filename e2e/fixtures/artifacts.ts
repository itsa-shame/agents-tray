import type { TestInfo } from '@playwright/test';
import * as fs from 'node:fs';
import * as path from 'node:path';
import type { TrayClient } from '../services/clients';
import type { Hub } from '../services/hub/hub';
import type { Sandbox } from '../services/sandbox/sandbox';

/** The engine's files a test keeps in its results folder (`engine/`), attached to the report when present. */
const ENGINE_FILES = ['ui-actions.jsonl', 'app-output.log', 'trees.json'] as const;

/** The hub's records as `engine/sink.jsonl`, attached to the report. */
export async function saveHubRecords(testInfo: TestInfo, hub: Hub): Promise<void> {
  const file = testInfo.outputPath('engine', 'sink.jsonl');
  fs.mkdirSync(path.dirname(file), { recursive: true });
  hub.save(file);
  await testInfo.attach('sink.jsonl', { path: file });
}

/** The visual trees of every window (`engine/trees.json`), for a failed test; nothing when the app is gone already. */
export async function saveTrees(app: TrayClient, artifactsDir: string): Promise<void> {
  try {
    const trees = await app.client.call('tree', { hidden: false });
    fs.writeFileSync(path.join(artifactsDir, 'trees.json'), JSON.stringify(trees, null, 2));
  } catch {
    // The app may be gone already; the journal and logs still tell what happened.
  }
}

/**
 * Attaches the journal, the app's output, the window trees and the app's and CLI's logs; on failure copies the
 * sandbox's data folder (settings database, status records) into `engine/data` and attaches the stand-ins' logs, before
 * the sandbox is removed.
 */
export async function attachAppArtifacts(testInfo: TestInfo, sandbox: Sandbox, artifactsDir: string,
  failed: boolean): Promise<void> {
  for (const name of ENGINE_FILES) {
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

  if (failed) await attachEmulatorLogs(testInfo, sandbox);
}

/**
 * The stand-ins' logs (e2e/sandbox/AgentsToolkit.Sandbox, EmulatorLogging, `<sandbox>/logs`): what each played program printed, and
 * their own trace (the hub, the steps and their failures). Read, not copied: an agent still running holds its file open.
 */
async function attachEmulatorLogs(testInfo: TestInfo, sandbox: Sandbox): Promise<void> {
  const emulatorLogs = path.join(path.dirname(sandbox.file), 'logs');
  if (!fs.existsSync(emulatorLogs)) return;

  for (const name of fs.readdirSync(emulatorLogs)) {
    await testInfo.attach(`emulator-logs/${name}`,
      { body: fs.readFileSync(path.join(emulatorLogs, name)), contentType: 'text/plain' });
  }
}
