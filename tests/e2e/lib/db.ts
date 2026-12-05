import * as fs from 'node:fs';
import * as path from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import type { Sandbox } from './sandbox';

/** The sandbox's settings database (<data>/agents-tray.db), opened read-only for one query. */
export function querySettings<T>(sandbox: Sandbox, sql: string, ...params: (string | number | null)[]): T[] {
  const file = path.join(sandbox.dataDir, 'agents-tray.db');
  if (!fs.existsSync(file)) return [];

  const db = new DatabaseSync(file, { readOnly: true });
  try {
    return db.prepare(sql).all(...params) as T[];
  } finally {
    db.close();
  }
}

/** agent_versions of an agent (`claude`, `codex`, `antigravity`): the tray's chosen install and the pinned version. */
export function agentVersion(sandbox: Sandbox, agent: string): { install: string | null; pinned: string | null } | null {
  const rows = querySettings<{ install: string | null; pinned: string | null }>(sandbox,
    'select av.install, av.pinned from agent_versions av where av.agent = ?', agent);
  return rows[0] ?? null;
}

/** general_settings.language: 'en' or 'ru'; null before the database exists. */
export function savedLanguage(sandbox: Sandbox): string | null {
  const rows = querySettings<{ language: string }>(sandbox, 'select gs.language from general_settings gs');
  return rows[0]?.language ?? null;
}
