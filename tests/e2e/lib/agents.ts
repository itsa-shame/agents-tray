import { spawn } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Hub } from './hub';
import { builtCli, isMac, isWindows, sandboxEmulatorExecutable, trayCli } from './paths';
import { addToUserPath, MAC_TOOLS, processEnv, type Sandbox } from './sandbox';
import { toolCommand, type ToolName } from './tools';

/** The agents the harness can put into a sandbox. */
export type AgentName = 'claude' | 'codex' | 'agy';

/**
 * How an agent gets installed: its own installer (the default), npm (the real one, with the hub as its registry), or
 * WinGet (the sandbox emulator's, from the hub's copy of WinGet's source).
 */
export type InstallVia = 'own' | 'npm' | 'winget';

export interface AgentInstallSpec {
  readonly agent: AgentName;
  readonly via?: InstallVia;
  /** The version to install; the channel's latest when left out. */
  readonly version?: string;
}

/**
 * An agent as a test names it: `claude` (its own installer, the latest version), `codex:npm`, `agy:winget`,
 * `claude@2.0.8`, `codex:npm@0.171.0` — a string, because Playwright reads an option array whose second item is an
 * object as a [value, options] pair.
 */
export type AgentSpec = AgentName | `${AgentName}:${InstallVia}` | `${AgentName}@${string}` |
  `${AgentName}:${InstallVia}@${string}` | AgentInstallSpec;

/** Each agent's package on npm (the Antigravity CLI has none) and on WinGet. */
export const PACKAGES: Readonly<Record<AgentName, { npm?: string; winget: string }>> = {
  claude: { npm: '@anthropic-ai/claude-code', winget: 'Anthropic.ClaudeCode' },
  codex: { npm: '@openai/codex', winget: 'OpenAI.Codex' },
  agy: { winget: 'Google.AntigravityCLI' },
};

export function normalise(spec: AgentSpec): Required<Pick<AgentInstallSpec, 'agent' | 'via'>> & AgentInstallSpec {
  if (typeof spec !== 'string') return { ...spec, via: spec.via ?? 'own' };

  const match = /^(claude|codex|agy)(?::(own|npm|winget))?(?:@(.+))?$/.exec(spec);
  if (!match) throw new Error(`Not an agent spec: ${spec} (agent[:own|npm|winget][@version]).`);
  return { agent: match[1] as AgentName, via: (match[2] ?? 'own') as InstallVia, version: match[3] };
}

/** The package managers the specs install with. */
export function toolsFor(specs: readonly AgentSpec[]): ToolName[] {
  return [...new Set(specs.map(normalise).map((spec) => spec.via).filter((via): via is ToolName => via !== 'own'))];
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
  const result = await run(command[0], command[1], { ...processEnv(sandbox), ...env }, sandbox.home);
  if (result.status !== 0) {
    throw new Error(`${original} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
  return result.stdout;
}

/** A package manager of the sandbox (npm, winget) run with these arguments, as a person runs it in a terminal. */
export async function runTool(sandbox: Sandbox, tool: ToolName, args: readonly string[]): Promise<string> {
  const { program, args: prefix } = toolCommand(sandbox, tool);
  const result = await run(program, [...prefix, ...args], processEnv(sandbox), sandbox.home);
  if (result.status !== 0) {
    throw new Error(`${tool} ${args.join(' ')} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
  return result.stdout;
}

/**
 * agents-tray-cli run in the sandbox the way a person runs it in a terminal (`input` on its stdin, as an agent pipes its
 * state to the status line); its output, whatever its exit code.
 */
export async function runCli(sandbox: Sandbox, args: readonly string[], input?: string): Promise<RunResult> {
  return run(trayCli(sandbox.dataDir), args, processEnv(sandbox), sandbox.home, input);
}

/** `agents-tray-cli install-statusline --agent <agent>` in the sandbox, as the app's installer runs it. */
export async function installStatusLine(sandbox: Sandbox, agent: 'claude' | 'antigravity'): Promise<void> {
  const result = await run(trayCli(sandbox.dataDir), ['install-statusline', '--agent', agent], processEnv(sandbox), sandbox.home);
  if (result.status !== 0) {
    throw new Error(`install-statusline ${agent} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
}

/**
 * Installs one agent the way the spec says, then signs it in (unless `signedIn` is false) and adds the app's status line
 * as its setup leaves it.
 */
export async function installAgent(sandbox: Sandbox, hub: Hub, spec: AgentSpec, signedIn = true): Promise<void> {
  const { agent, via, version } = normalise(spec);
  switch (via) {
    case 'own':
      await ownInstaller(sandbox, hub, agent, version);
      addToUserPath(sandbox, ownBinFolder(sandbox, agent));
      break;
    case 'npm': {
      const npm = PACKAGES[agent].npm;
      if (!npm) throw new Error(`${agent} is not on npm.`);
      await runTool(sandbox, 'npm', ['install', '--global', version ? `${npm}@${version}` : npm]);
      break;
    }
    case 'winget':
      await runTool(sandbox, 'winget', ['install', '--id', PACKAGES[agent].winget, '--exact',
        ...(version ? ['--version', version] : []), '--accept-package-agreements', '--accept-source-agreements']);
      break;
  }
  await setUp(sandbox, agent, signedIn);
}

/** Installs the named agents (and the terminal they start in) before the app starts; `signedOut` ones are not signed in. */
export async function installAgents(sandbox: Sandbox, hub: Hub, specs: readonly AgentSpec[],
  signedOut: readonly AgentName[] = []): Promise<void> {
  installShellTools(sandbox);
  for (const spec of specs) await installAgent(sandbox, hub, spec, !signedOut.includes(normalise(spec).agent));
}

/**
 * The machine's programs the app drives, as copies of the sandbox emulator in the sandbox's `bin`: the terminal
 * (`wt.exe` on Windows, `xdg-terminal-exec` on Linux — both first on PATH —, `osascript` for Terminal.app on macOS)
 * and the key store (`secret-tool` on Linux, `security` on macOS; macOS' two are mapped from their absolute paths in
 * sandbox.json). Returns the files.
 */
export function installShellTools(sandbox: Sandbox): string[] {
  const names = isWindows ? ['wt.exe'] : isMac ? Object.keys(MAC_TOOLS) : ['xdg-terminal-exec', 'secret-tool'];
  const files = names.map((name) => copyExecutable(sandboxEmulatorExecutable(), path.join(sandbox.bin, name)));
  // macOS: the helper the app's bundle would install (a Debug bundle has none).
  if (isMac) files.push(copyExecutable(builtCli(), trayCli(sandbox.dataDir)));
  return files;
}

function copyExecutable(source: string, file: string): string {
  if (!fs.existsSync(file)) {
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.copyFileSync(source, file);
    if (!isWindows) fs.chmodSync(file, 0o755);
  }
  return file;
}

/**
 * The folder an agent's own installer runs it from, which joins the user's Path: Codex's and the Antigravity CLI's
 * installers add it themselves, Claude Code's tells the person to.
 */
export function ownBinFolder(sandbox: Sandbox, agent: AgentName): string {
  if (agent === 'codex' && isWindows) return path.join(sandbox.localAppData, 'Programs', 'OpenAI', 'Codex', 'bin');
  if (agent === 'agy' && isWindows) return path.join(sandbox.localAppData, 'agy', 'bin');
  return path.join(sandbox.home, '.local', 'bin');
}

/**
 * The agent's own installer: Claude Code's native installer (claude.ai/install, a version as its argument), Codex's
 * standalone installer (chatgpt.com/codex/install, CODEX_RELEASE), the Antigravity CLI's install script
 * (antigravity.google/cli/install, always the manifest's build).
 */
async function ownInstaller(sandbox: Sandbox, hub: Hub, agent: AgentName, version: string | undefined): Promise<void> {
  const script = isWindows ? 'ps1' : 'sh';
  switch (agent) {
    case 'claude':
      await runInstallScript(sandbox, hub, `https://claude.ai/install.${script}`, version ? [version] : []);
      break;
    case 'codex':
      await runInstallScript(sandbox, hub, `https://chatgpt.com/codex/install.${script}`, [],
        version ? { CODEX_RELEASE: version } : {});
      break;
    case 'agy':
      if (version) throw new Error('The Antigravity CLI\'s install script always installs the latest build.');
      await runInstallScript(sandbox, hub, `https://antigravity.google/cli/install.${script}`);
      break;
  }
}

/**
 * What a person does after installing, once per agent: Claude gets the app's status line; Codex is signed in with
 * ChatGPT as `codex login` leaves it; agy is signed in (its token file) and gets the status line. Without the sign-in
 * Codex has no auth.json and agy no token file (nor any other trace of a signed-in run).
 */
async function setUp(sandbox: Sandbox, agent: AgentName, signedIn: boolean): Promise<void> {
  switch (agent) {
    case 'claude':
      await installStatusLine(sandbox, 'claude');
      break;
    case 'codex': {
      const auth = path.join(sandbox.home, '.codex', 'auth.json');
      if (!signedIn || fs.existsSync(auth)) return;
      fs.mkdirSync(path.dirname(auth), { recursive: true });
      fs.writeFileSync(auth, JSON.stringify({
        auth_mode: 'chatgpt',
        OPENAI_API_KEY: null,
        tokens: { id_token: 'emulated', access_token: 'emulated', refresh_token: 'emulated', account_id: 'emulated-account' },
        last_refresh: new Date().toISOString(),
      }, null, 2));
      break;
    }
    case 'agy': {
      const token = path.join(sandbox.home, '.gemini', 'antigravity-cli', 'antigravity-oauth-token');
      fs.mkdirSync(path.dirname(token), { recursive: true });
      if (signedIn) fs.writeFileSync(token, JSON.stringify({ access_token: 'emulated', token_type: 'Bearer', expiry: '2099-01-01T00:00:00Z' }));
      await installStatusLine(sandbox, 'antigravity');
      break;
    }
  }
}

export interface RunResult {
  readonly status: number | null;
  readonly stdout: string;
  readonly stderr: string;
}

const RUN_TIMEOUT_MS = 120_000;

function run(program: string, args: readonly string[], env: Readonly<Record<string, string>>,
  cwd: string, input?: string): Promise<RunResult> {
  return new Promise((resolve, reject) => {
    const child = spawn(program, [...args], { env, cwd, windowsHide: true });
    child.stdin.end(input ?? '');
    let stdout = '';
    let stderr = '';
    child.stdout.on('data', (chunk: Buffer) => { stdout += chunk.toString('utf8'); });
    child.stderr.on('data', (chunk: Buffer) => { stderr += chunk.toString('utf8'); });
    const timer = setTimeout(() => child.kill(), RUN_TIMEOUT_MS);
    child.on('error', (error) => { clearTimeout(timer); reject(error); });
    child.on('close', (status) => { clearTimeout(timer); resolve({ status, stdout, stderr }); });
  });
}
