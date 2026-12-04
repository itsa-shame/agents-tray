import { spawn } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Hub } from './hub';
import { appExecutable, isWindows, repoRoot, requireFile } from './paths';
import type { Sandbox } from './sandbox';

/** The agents the harness can put into a sandbox. */
export type AgentName = 'claude' | 'codex' | 'agy';

/** The emulators' single-file build (scripts/build-app.mjs publishes it here). */
export function emulatorExecutable(): string {
  return requireFile(path.join(repoRoot, 'tests', 'e2e', '.build', 'emulators', isWindows ? 'agent-emulator.exe' : 'agent-emulator'),
    'Build it with `pnpm build:app`.');
}

/** agents-tray-cli next to the test build (a Debug build copies it there). */
export function cliExecutable(): string {
  return requireFile(path.join(path.dirname(appExecutable()), isWindows ? 'agents-tray-cli.exe' : 'agents-tray-cli'),
    'The test build has no CLI beside it.');
}

/**
 * Runs an agent's own install script from the hub in the sandbox, the way a person pastes it: `irm <url> | iex` in
 * PowerShell on Windows (with its arguments), `curl -fsSL <url> | bash -s -- <args>` elsewhere.
 */
export async function runInstallScript(sandbox: Sandbox, hub: Hub, original: string, args: readonly string[] = [],
  env: Readonly<Record<string, string>> = {}): Promise<string> {
  const url = `${hub.url}net/${original.replace(/^https:\/\//, '')}`;
  const command = isWindows
    ? ['powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command',
      `& ([scriptblock]::Create((Invoke-RestMethod '${url}'))) ${args.map((arg) => `'${arg}'`).join(' ')}`]] as const
    : ['bash', ['-c', `curl -fsSL '${url}' | bash -s -- ${args.map((arg) => `'${arg}'`).join(' ')}`]] as const;
  // Asynchronously: the hub that serves the script runs in this process.
  const result = await run(command[0], command[1], { ...sandbox.env, ...env }, sandbox.home);
  if (result.status !== 0) {
    throw new Error(`${original} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
  return result.stdout;
}

/** `agents-tray-cli install-statusline --agent <agent>` in the sandbox, as the app's installer runs it. */
export async function installStatusLine(sandbox: Sandbox, agent: 'claude' | 'antigravity'): Promise<void> {
  const result = await run(cliExecutable(), ['install-statusline', '--agent', agent], sandbox.env, sandbox.home);
  if (result.status !== 0) {
    throw new Error(`install-statusline ${agent} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
}

/** Claude Code through its native installer (claude.ai/install), then the app's status line. */
export async function installClaude(sandbox: Sandbox, hub: Hub, version?: string): Promise<void> {
  await runInstallScript(sandbox, hub, isWindows ? 'https://claude.ai/install.ps1' : 'https://claude.ai/install.sh',
    version ? [version] : []);
  await installStatusLine(sandbox, 'claude');
}

/** Codex through its standalone installer (chatgpt.com/codex/install), signed in with ChatGPT as `codex login` leaves it. */
export async function installCodex(sandbox: Sandbox, hub: Hub, version?: string): Promise<void> {
  await runInstallScript(sandbox, hub,
    isWindows ? 'https://chatgpt.com/codex/install.ps1' : 'https://chatgpt.com/codex/install.sh', [],
    version ? { CODEX_RELEASE: version } : {});
  const auth = path.join(sandbox.home, '.codex', 'auth.json');
  fs.mkdirSync(path.dirname(auth), { recursive: true });
  fs.writeFileSync(auth, JSON.stringify({
    auth_mode: 'chatgpt',
    OPENAI_API_KEY: null,
    tokens: { id_token: 'emulated', access_token: 'emulated', refresh_token: 'emulated', account_id: 'emulated-account' },
    last_refresh: new Date().toISOString(),
  }, null, 2));
}

/** The Antigravity CLI through its install script (antigravity.google/cli/install), signed in, with the app's status line. */
export async function installAgy(sandbox: Sandbox, hub: Hub): Promise<void> {
  await runInstallScript(sandbox, hub,
    isWindows ? 'https://antigravity.google/cli/install.ps1' : 'https://antigravity.google/cli/install.sh');
  const token = path.join(sandbox.home, '.gemini', 'antigravity-cli', 'antigravity-oauth-token');
  fs.mkdirSync(path.dirname(token), { recursive: true });
  fs.writeFileSync(token, JSON.stringify({ access_token: 'emulated', token_type: 'Bearer', expiry: '2099-01-01T00:00:00Z' }));
  await installStatusLine(sandbox, 'antigravity');
}

/** The stand-in terminal, first on the sandbox's PATH: wt.exe on Windows. */
export function installTerminal(sandbox: Sandbox): string | null {
  if (!isWindows) return null;

  const file = path.join(sandbox.bin, 'wt.exe');
  fs.copyFileSync(emulatorExecutable(), file);
  return file;
}

/** Installs the named agents (and the terminal they start in) before the app starts. */
export async function installAgents(sandbox: Sandbox, hub: Hub, agents: readonly AgentName[]): Promise<void> {
  installTerminal(sandbox);
  for (const agent of agents) {
    switch (agent) {
      case 'claude':
        await installClaude(sandbox, hub);
        break;
      case 'codex':
        await installCodex(sandbox, hub);
        break;
      case 'agy':
        await installAgy(sandbox, hub);
        break;
    }
  }
}

interface RunResult {
  readonly status: number | null;
  readonly stdout: string;
  readonly stderr: string;
}

const RUN_TIMEOUT_MS = 120_000;

function run(program: string, args: readonly string[], env: Readonly<Record<string, string>>,
  cwd: string): Promise<RunResult> {
  return new Promise((resolve, reject) => {
    const child = spawn(program, [...args], { env, cwd, windowsHide: true });
    let stdout = '';
    let stderr = '';
    child.stdout.on('data', (chunk: Buffer) => { stdout += chunk.toString('utf8'); });
    child.stderr.on('data', (chunk: Buffer) => { stderr += chunk.toString('utf8'); });
    const timer = setTimeout(() => child.kill(), RUN_TIMEOUT_MS);
    child.on('error', (error) => { clearTimeout(timer); reject(error); });
    child.on('close', (status) => { clearTimeout(timer); resolve({ status, stdout, stderr }); });
  });
}
