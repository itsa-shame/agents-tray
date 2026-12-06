import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Sandbox } from './sandbox';

/** A Claude status-line record (<data>/status/<session>.json), as agents-tray-cli statusline saved it. */
export interface StatusRecord {
  readonly sessionId: string;
  readonly accountId: string;
  readonly model?: string;
  readonly contextPercent?: number;
  readonly contextWindowSize?: number;
  readonly usedTokens?: number;
  readonly [field: string]: unknown;
}

/** The Antigravity status records (<data>/antigravity/<key>.json) the status line saved, as read now. */
export function readAgyRecords(sandbox: Sandbox): Array<Record<string, unknown>> {
  const folder = path.join(sandbox.dataDir, 'antigravity');
  if (!fs.existsSync(folder)) return [];

  return fs.readdirSync(folder).filter((name) => name.endsWith('.json')).flatMap((name) => {
    try {
      return [JSON.parse(fs.readFileSync(path.join(folder, name), 'utf8')) as Record<string, unknown>];
    } catch {
      return [];
    }
  });
}

/** The session's status record, or null while the status line has not saved one. */
export function readStatusRecord(sandbox: Sandbox, sessionId: string): StatusRecord | null {
  const file = path.join(sandbox.dataDir, 'status', `${sessionId}.json`);
  if (!fs.existsSync(file)) return null;

  try {
    return JSON.parse(fs.readFileSync(file, 'utf8')) as StatusRecord;
  } catch {
    return null;
  }
}
