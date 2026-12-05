import * as path from 'node:path';
import { agyBuildUrl } from '../hub/installs';
import { type AgentName, ownBinFolder } from './agents';
import { isMac, isWindows } from './paths';
import type { Sandbox } from './sandbox';

/**
 * Where an agent's files are and which command lines the app shows, on this OS (docs/testing/<os>/): the specs check
 * these instead of spelling out Windows paths.
 */

/** A program's file name on this OS (`claude.exe` on Windows). */
export function exe(name: string): string {
  return isWindows ? `${name}.exe` : name;
}

/** Claude's native launcher: ~/.local/bin/claude(.exe). */
export function nativeClaude(sandbox: Sandbox): string {
  return path.join(sandbox.home, '.local', 'bin', exe('claude'));
}

/** An agent's executable as its own installer leaves it (lib/agents.ts ownBinFolder). */
export function ownExecutable(sandbox: Sandbox, agent: AgentName): string {
  return path.join(ownBinFolder(sandbox, agent), exe(agent));
}

/** npm's prefix in the sandbox and the launcher it makes for a package's command (`claude.cmd` on Windows). */
export function npmPrefix(sandbox: Sandbox): string {
  return isWindows ? path.join(sandbox.appData, 'npm') : path.join(sandbox.home, '.npm-global');
}

export function npmShim(sandbox: Sandbox, command: string): string {
  return isWindows ? path.join(npmPrefix(sandbox), `${command}.cmd`) : path.join(npmPrefix(sandbox), 'bin', command);
}

/** Each agent's own install script, as the app runs it: PowerShell's on Windows, the shell script and its shell elsewhere. */
export const INSTALL_SCRIPTS: Readonly<Record<AgentName, { ps1: string; sh: string; runner: 'bash' | 'sh' }>> = {
  claude: { ps1: 'https://claude.ai/install.ps1', sh: 'https://claude.ai/install.sh', runner: 'bash' },
  codex: { ps1: 'https://chatgpt.com/codex/install.ps1', sh: 'https://chatgpt.com/codex/install.sh', runner: 'sh' },
  agy: { ps1: 'https://antigravity.google/cli/install.ps1', sh: 'https://antigravity.google/cli/install.sh', runner: 'bash' },
};

/** Windows PowerShell, which the app runs install scripts with on Windows. */
export const POWERSHELL = path.join(process.env.SystemRoot ?? 'C:\\Windows', 'System32', 'WindowsPowerShell', 'v1.0',
  'powershell.exe');

/** The URL as the sandbox serves it: the hub's copy of the internet. */
export function hubUrlOf(hubUrl: string, url: string): string {
  return url.replace('https://', `${hubUrl}net/`);
}

/** The command line of an agent's own install script as the page shows it and the CLI logs it. */
export function scriptCommandLine(hubUrl: string, agent: AgentName): string {
  const script = INSTALL_SCRIPTS[agent];
  return isWindows
    ? `${POWERSHELL} -NoProfile -ExecutionPolicy Bypass -Command 'irm ${hubUrlOf(hubUrl, script.ps1)} | iex'`
    : `/bin/sh -c 'curl -fsSL ${hubUrlOf(hubUrl, script.sh)} | ${script.runner}'`;
}

/** npm in the sandbox: the copy of Node.js under <programs>/nodejs (npm.cmd on Windows, bin/npm elsewhere). */
export function npmExecutable(sandbox: Sandbox): string {
  const nodejs = path.join(sandbox.programFiles, 'nodejs');
  return isWindows ? path.join(nodejs, 'npm.cmd') : path.join(nodejs, 'bin', 'npm');
}

/** The OS's package manager the app offers after npm (InstallPlans.Methods): WinGet on Windows, Homebrew on macOS. */
export const PLATFORM_METHOD: { value: string; text: string; tool: string } | null = isWindows
  ? { value: 'WinGet', text: 'WinGet', tool: 'winget' }
  : isMac ? { value: 'Homebrew', text: 'Homebrew', tool: 'brew' } : null;

/** The select options of an agent's install methods: its own installer (recommended), npm when it has a package, then the OS's. */
export function methodOptions(own: { value: string; text: string }, npm: boolean): Array<{ value: string; text: string }> {
  return [
    { value: own.value, text: `${own.text} (recommended)` },
    ...(npm ? [{ value: 'Npm', text: 'npm' }] : []),
    ...(PLATFORM_METHOD ? [{ value: PLATFORM_METHOD.value, text: PLATFORM_METHOD.text }] : []),
  ];
}

/** This machine's architecture as the agents' downloads name it. */
const ARCH: 'x64' | 'arm64' = process.arch === 'arm64' ? 'arm64' : 'x64';

/** Claude Code's platform folder on its download server (`win32-x64`, `linux-x64`, `darwin-arm64`). */
export const CLAUDE_PLATFORM = `${isWindows ? 'win32' : isMac ? 'darwin' : 'linux'}-${ARCH}`;

/** Codex's package target (`x86_64-pc-windows-msvc`, `x86_64-unknown-linux-musl`, `aarch64-apple-darwin`). */
export const CODEX_TARGET = `${ARCH === 'arm64' ? 'aarch64' : 'x86_64'}-${isWindows
  ? 'pc-windows-msvc' : isMac ? 'apple-darwin' : 'unknown-linux-musl'}`;

/** The Antigravity CLI's platform in its updater's manifest name and build URLs. */
const AGY_OS: 'windows' | 'darwin' | 'linux' = isWindows ? 'windows' : isMac ? 'darwin' : 'linux';

/** The hub calls (`GET host/path`) of each agent's downloads on this machine. */
export const DOWNLOADS = {
  claudeBuild: (version: string): string =>
    `GET downloads.claude.ai/claude-code-releases/${version}/${CLAUDE_PLATFORM}/${exe('claude')}`,
  codexPackage: (version: string): string =>
    `GET releases.openai.com/codex/releases/${version}/codex-package-${CODEX_TARGET}.tar.gz`,
  agyManifest: (): string =>
    `GET antigravity-cli-auto-updater-974169037036.us-central1.run.app/manifests/${AGY_OS}_${ARCH === 'arm64' ? 'arm64' : 'amd64'}.json`,
  agyBuild: (version: string): string => `GET ${agyBuildUrl(version, AGY_OS, ARCH).replace(/^https:\/\//, '')}`,
  installScript: (agent: AgentName): string =>
    `GET ${(isWindows ? INSTALL_SCRIPTS[agent].ps1 : INSTALL_SCRIPTS[agent].sh).replace(/^https:\/\//, '')}`,
};

/** A file of a package npm installed globally: `<prefix>/node_modules/…` on Windows, `<prefix>/lib/node_modules/…` elsewhere. */
export function npmPackageFile(sandbox: Sandbox, ...parts: string[]): string {
  return isWindows
    ? path.join(npmPrefix(sandbox), 'node_modules', ...parts)
    : path.join(npmPrefix(sandbox), 'lib', 'node_modules', ...parts);
}

/**
 * The CLI's `run` arguments a terminal gets for a new agent in `folder`: Linux terminals start the CLI with no shell,
 * so `--cwd <folder>` follows `run` there (LinuxTerminalCommands).
 */
export function runArguments(folder: string, ...rest: string[]): string[] {
  return isWindows || isMac ? ['run', ...rest] : ['run', '--cwd', folder, ...rest];
}
