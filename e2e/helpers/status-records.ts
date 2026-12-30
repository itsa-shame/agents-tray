import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Sandbox } from '../services/sandbox/sandbox';
import { readJsonFiles } from './files';

/** A Claude status-line record (<data>/status/<session>.json), as agents-toolkit-cli statusline saved it. */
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
  return readJsonFiles(path.join(sandbox.dataDir, 'antigravity'));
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
