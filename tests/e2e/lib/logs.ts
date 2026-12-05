import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Sandbox } from './sandbox';

/** The app's (`app`) or the CLI's (`cli`) log lines in the sandbox's data folder, every file in name order. */
export function logLines(sandbox: Sandbox, log: 'app' | 'cli'): string[] {
  const folder = path.join(sandbox.dataDir, 'logs');
  if (!fs.existsSync(folder)) return [];

  return fs.readdirSync(folder)
    .filter((name) => name.startsWith(`${log}-`) && name.endsWith('.log'))
    .sort()
    .flatMap((name) => fs.readFileSync(path.join(folder, name), 'utf8').split(/\r?\n/))
    .filter((line) => line.length > 0);
}

/** The messages of the log's lines, without the timestamp, level and source each line starts with. */
export function logMessages(sandbox: Sandbox, log: 'app' | 'cli'): string[] {
  return logLines(sandbox, log).map(message);
}

/** Waits until a line of the log contains `text`; its message. */
export async function waitForLog(sandbox: Sandbox, log: 'app' | 'cli', text: string, timeoutMs = 30_000): Promise<string> {
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const found = logMessages(sandbox, log).find((line) => line.includes(text));
    if (found) return found;
    if (Date.now() > deadline) {
      throw new Error(`No '${text}' in ${log}-*.log within ${timeoutMs} ms; last lines:\n` +
        logLines(sandbox, log).slice(-15).join('\n'));
    }
    await new Promise((resolve) => setTimeout(resolve, 250));
  }
}

/** `2026-12-04 21:06:39.801 +01:00 INF AgentsTray.Cli.Commands.SwitchCommand: Done: Codex 0.172.0.` → the message. */
function message(line: string): string {
  const match = /^\S+ \S+(?: [+-]\d{2}:\d{2})? \[?[A-Z]{3}\]? (?:[\w.`]+: )?(.*)$/.exec(line);
  return match ? match[1] : line;
}
