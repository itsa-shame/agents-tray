import { execFileSync } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import { CLIENT } from '../services/clients';
import { processEnv } from '../services/sandbox/environment';
import type { Sandbox } from '../services/sandbox/sandbox';

const EXPORT_TIMEOUT_MS = 30_000;
let copies = 0;

/** The settings database's file in the sandbox's data folder. */
export function settingsDatabase(sandbox: Sandbox): string {
  return path.join(sandbox.dataDir, 'settings.db');
}

/**
 * One query on the sandbox's settings database (<data>/settings.db). It is encrypted, so the CLI writes a plain copy
 * (agents-toolkit-cli settings-export) for the query; the copy goes right after.
 */
export function querySettings<T>(sandbox: Sandbox, sql: string, ...params: (string | number | null)[]): T[] {
  if (!fs.existsSync(settingsDatabase(sandbox))) return [];

  const copy = path.join(sandbox.temp, `settings-${process.pid}-${copies++}.db`);
  try {
    execFileSync(CLIENT.cli(sandbox.dataDir), ['settings-export', copy],
      { env: processEnv(sandbox), cwd: sandbox.home, timeout: EXPORT_TIMEOUT_MS, stdio: 'pipe' });
    const db = new DatabaseSync(copy, { readOnly: true });
    try {
      return db.prepare(sql).all(...params) as T[];
    } finally {
      db.close();
    }
  } finally {
    fs.rmSync(copy, { force: true });
  }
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
  return generalSettings(sandbox)?.language ?? null;
}

/** general_settings.last_folder: the folder new agents start in; null before one is saved. */
export function lastFolder(sandbox: Sandbox): string | null {
  return generalSettings(sandbox)?.last_folder ?? null;
}

/** general_settings and history_folders in full, to compare before and after a change that must not save. */
export function settingsDump(sandbox: Sandbox): unknown {
  return {
    general: querySettings(sandbox, 'select * from general_settings gs'),
    folders: querySettings(sandbox, 'select * from history_folders hf order by hf.folder, hf.kind'),
  };
}

/** agent_versions of an agent (`claude`, `codex`, `antigravity`): the tray's chosen install and the pinned version. */
export function agentVersion(sandbox: Sandbox, agent: string): { install: string | null; pinned: string | null } | null {
  return querySettings<{ install: string | null; pinned: string | null }>(sandbox,
    'select av.install, av.pinned from agent_versions av where av.agent = ?', agent)[0] ?? null;
}

/** launch_agents.default_config_id of an agent: its default launch configuration; null for none. */
export function defaultConfig(sandbox: Sandbox, agent: string): string | null {
  return querySettings<{ default_config_id: string | null }>(sandbox,
    'select la.default_config_id from launch_agents la where la.agent = ?', agent)[0]?.default_config_id ?? null;
}

/** A row of the accounts table (a subscription). */
export interface AccountRow {
  readonly account_id: string;
  readonly agent: string;
  readonly name: string;
  readonly is_main: number;
  /** The master of its agent (schema 8). */
  readonly is_master: number;
}

/** A subscription's row, or undefined while it is not saved. */
export function account(sandbox: Sandbox, accountId: string): AccountRow | undefined {
  return querySettings<AccountRow>(sandbox,
    'select a.account_id, a.agent, a.name, a.is_main, a.is_master from accounts a where a.account_id = ?',
    accountId)[0];
}

/** Whether a subscription is connected to the shared memory (accounts.shared_memory); undefined while it is not saved. */
export function sharedMemory(sandbox: Sandbox, accountId: string): boolean | undefined {
  const row = querySettings<{ shared_memory: number }>(sandbox,
    'select a.shared_memory from accounts a where a.account_id = ?', accountId)[0];
  return row === undefined ? undefined : row.shared_memory === 1;
}

/** Whether a subscription is connected to the shared toolkit (accounts.shared_toolkit); undefined while it is not saved. */
export function sharedToolkit(sandbox: Sandbox, accountId: string): boolean | undefined {
  const row = querySettings<{ shared_toolkit: number }>(sandbox,
    'select a.shared_toolkit from accounts a where a.account_id = ?', accountId)[0];
  return row === undefined ? undefined : row.shared_toolkit === 1;
}

/** A subscription of this computer's browser profile (browser_profiles), or undefined when it has none. */
export function browserProfile(sandbox: Sandbox, accountId: string): { browser: string; folder: string } | undefined {
  return querySettings<{ browser: string; folder: string }>(sandbox,
    'select bp.browser, bp.folder from browser_profiles bp where bp.machine_id = ? and bp.account_id = ?',
    'local', accountId)[0];
}

/** Every subscription, by agent, the main one of each first. */
export function accounts(sandbox: Sandbox): AccountRow[] {
  return querySettings<AccountRow>(sandbox,
    'select a.account_id, a.agent, a.name, a.is_main, a.is_master from accounts a ' +
    'order by a.agent, a.is_main desc, a.account_id');
}

/** The global shortcut saved for an action (hotkeys.hotkey), or undefined for none. */
export function savedHotkey(sandbox: Sandbox, action: string): string | undefined {
  return querySettings<{ hotkey: string }>(sandbox, 'select h.hotkey from hotkeys h where h.action = ?', action)[0]?.hotkey;
}

/** general_settings.launch_app: the default launch method's code; null = the system's terminal. */
export function defaultLaunchApp(sandbox: Sandbox): string | null {
  return querySettings<{ launch_app: string | null }>(sandbox,
    'select gs.launch_app from general_settings gs')[0]?.launch_app ?? null;
}

/** A subscription's own launch method (launch_methods), or null when it follows the default. */
export function subscriptionLaunchApp(sandbox: Sandbox, agent: string, accountId: string): string | null {
  return querySettings<{ app_id: string }>(sandbox,
    'select lm.app_id from launch_methods lm where lm.agent = ? and lm.account_id = ?', agent, accountId)[0]?.app_id ?? null;
}
