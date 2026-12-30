import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Sandbox } from '../services/sandbox/sandbox';
import { eventually } from './wait';

/**
 * The app's log (`app-*.log`: what the tray's own UI does), the backend's (`backend-*.log`: the process the app starts,
 * which keeps the settings, scans, launches) or the CLI's (`cli-*.log`).
 */
export type LogKind = 'app' | 'backend' | 'cli';

/** The app's, the backend's or the CLI's log lines in the sandbox's data folder, every file in name order. */
export function logLines(sandbox: Sandbox, log: LogKind): string[] {
  const folder = path.join(sandbox.dataDir, 'logs');
  if (!fs.existsSync(folder)) return [];

  return fs.readdirSync(folder)
    .filter((name) => name.startsWith(`${log}-`) && name.endsWith('.log'))
    .sort()
    .flatMap((name) => fs.readFileSync(path.join(folder, name), 'utf8').split(/\r?\n/))
    .filter((line) => line.length > 0);
}

/** The messages of the log's lines, without the timestamp, level and source each line starts with. */
export function logMessages(sandbox: Sandbox, log: LogKind): string[] {
  return logLines(sandbox, log).map(message);
}

/** Waits until a line of the log contains `text`; its message. */
export function waitForLog(sandbox: Sandbox, log: LogKind, text: string, timeoutMs = 30_000): Promise<string> {
  return eventually(() => logMessages(sandbox, log).find((line) => line.includes(text)), {
    timeoutMs,
    intervalMs: 250,
    message: () => `No '${text}' in ${log}-*.log within ${timeoutMs} ms; last lines:\n` +
      logLines(sandbox, log).slice(-15).join('\n'),
  });
}

/** `2026-12-04 21:06:39.801 +01:00 INF AgentsToolkit.Cli.Commands.SwitchCommand: Done: Codex 0.172.0.` → the message. */
function message(line: string): string {
  const match = /^\S+ \S+(?: [+-]\d{2}:\d{2})? \[?[A-Z]{3}\]? (?:[\w.`]+: )?(.*)$/.exec(line);
  return match ? match[1] : line;
}
