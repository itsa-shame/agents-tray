import * as crypto from 'crypto';
import * as vscode from 'vscode';
import { CLOSE_COMMAND_ENV } from '../../src/core/constants';

export const EXTENSION_ID = 'agentstoolkit.agents-toolkit-launcher';

function required(name: string): string {
  const value = process.env[name];
  if (!value) throw new Error(`${name} is not set: run these tests through \`npm run test:integration\`.`);
  return value;
}

/** The scratch folders .vscode-test.mjs made and passed to VS Code's environment. */
export const fixture = {
  data: required('AGENTS_TOOLKIT_DATA'),
  cli: required('AGENTS_TOOLKIT_TEST_CLI'),
  workspace: required('AGENTS_TOOLKIT_TEST_WORKSPACE'),
  /** The command the extension runs for ide.close in this run, in place of closing the window. */
  closeCommand: required(CLOSE_COMMAND_ENV),
};

export function newId(): string {
  return crypto.randomBytes(16).toString('hex');
}

/** `ide.open`'s parameters for the opened workspace, running the fake CLI. */
export function openParams(launch: string, overrides: Record<string, unknown> = {}): Record<string, unknown> {
  const folder = typeof overrides.folder === 'string' ? overrides.folder : fixture.workspace;
  return {
    launch,
    folder,
    title: `Agent ${launch.slice(0, 8)}`,
    command: [fixture.cli, 'run', '--cwd', folder, '--launch', launch],
    ...overrides,
  };
}

export function terminalTitled(title: string): vscode.Terminal | undefined {
  return vscode.window.terminals.find((terminal) => terminal.name === title);
}

export function sleep(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

/** Polls until `probe` returns something truthy; fails after `timeoutMs` naming what it waited for. */
export async function waitFor<T>(probe: () => T | undefined | null | false, what: string, timeoutMs = 15000): Promise<T> {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const value = probe();
    if (value) return value;
    if (Date.now() > deadline) throw new Error(`Timed out after ${timeoutMs} ms waiting for ${what}.`);
    await sleep(100);
  }
}
