import * as fs from 'node:fs';
import * as path from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import type { Sandbox } from './sandbox';

const BUSY_TIMEOUT_MS = 5_000;

/**
 * The sandbox's settings database (<data>/agents-tray.db), opened read-only for one query; while the app writes, the
 * query waits for it (SQLite's busy timeout) instead of failing with "database is locked".
 */
export function querySettings<T>(sandbox: Sandbox, sql: string, ...params: (string | number | null)[]): T[] {
  const file = path.join(sandbox.dataDir, 'agents-tray.db');
  if (!fs.existsSync(file)) return [];

  const db = new DatabaseSync(file, { readOnly: true, timeout: BUSY_TIMEOUT_MS });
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

/** The one general_settings row, or null before the database exists. */
export interface GeneralSettings {
  readonly language: string;
  readonly terminal: string;
  readonly terminal_app: string | null;
  readonly default_agent: string;
  readonly pinned_folder: string | null;
  readonly last_folder: string | null;
  readonly subscription_view: string | null;
}

export function generalSettings(sandbox: Sandbox): GeneralSettings | null {
  return querySettings<GeneralSettings>(sandbox,
    'select gs.language, gs.terminal, gs.terminal_app, gs.default_agent, gs.pinned_folder, gs.last_folder, ' +
    'gs.subscription_view from general_settings gs')[0] ?? null;
}

/** general_settings.language: 'en' or 'ru'; null before the database exists. */
export function savedLanguage(sandbox: Sandbox): string | null {
  const rows = querySettings<{ language: string }>(sandbox, 'select gs.language from general_settings gs');
  return rows[0]?.language ?? null;
}
