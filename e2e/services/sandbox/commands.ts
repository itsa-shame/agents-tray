import { isWindows } from '../../helpers/paths';
import { run, type RunResult } from '../../helpers/process';
import { CLIENT } from '../clients';
import type { Hub } from '../hub/hub';
import { processEnv } from './environment';
import type { Sandbox } from './sandbox';
import { toolCommand, type ToolName } from './tools';

/**
 * What a person runs in a terminal of the sandbox (not the app's terminal): agents-toolkit-cli, a package manager, an
 * agent's install script. Each runs with the environment a process started from the desktop gets (processEnv).
 */

/**
 * agents-toolkit-cli run in the sandbox the way a person runs it in a terminal (`input` on its stdin, as an agent pipes its
 * state to the status line); its output, whatever its exit code.
 */
export function runCli(sandbox: Sandbox, args: readonly string[], input?: string): Promise<RunResult> {
  return run(CLIENT.cli(sandbox.dataDir), args, processEnv(sandbox), sandbox.home, input);
}

/** `agents-toolkit-cli install-statusline --agent <agent>` in the sandbox, as the app's installer runs it. */
export async function installStatusLine(sandbox: Sandbox, agent: 'claude' | 'antigravity'): Promise<void> {
  const result = await runCli(sandbox, ['install-statusline', '--agent', agent]);
  if (result.status !== 0) {
    throw new Error(`install-statusline ${agent} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
}

/** A package manager of the sandbox (npm, winget) run with these arguments; its output (throws when it fails). */
export async function runTool(sandbox: Sandbox, tool: ToolName, args: readonly string[]): Promise<string> {
  const { program, args: prefix } = toolCommand(sandbox, tool);
  const result = await run(program, [...prefix, ...args], processEnv(sandbox), sandbox.home);
  if (result.status !== 0) {
    throw new Error(`${tool} ${args.join(' ')} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
  return result.stdout;
}

/**
 * Runs an agent's own install script from the hub in the sandbox, the way a person pastes it: `irm <url> | iex` in
 * PowerShell on Windows (with its arguments), `curl -fsSL <url> | bash -s -- <args>` elsewhere.
 */
export async function runInstallScript(sandbox: Sandbox, hub: Hub, original: string, args: readonly string[] = [],
  env: Readonly<Record<string, string>> = {}): Promise<string> {
  const url = `${hub.url}net/${original.replace(/^https:\/\//, '')}`;
  const quoted = args.map((arg) => `'${arg}'`).join(' ');
  const [program, programArgs] = isWindows
    ? ['powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-Command',
      `& ([scriptblock]::Create((Invoke-RestMethod '${url}'))) ${quoted}`]] as const
    : ['bash', ['-c', `curl -fsSL '${url}' | bash -s -- ${quoted}`]] as const;
  // Asynchronously: the hub that serves the script runs in this process.
  const result = await run(program, programArgs, { ...processEnv(sandbox), ...env }, sandbox.home);
  if (result.status !== 0) {
    throw new Error(`${original} failed (${result.status}): ${result.stderr || result.stdout}`);
  }
  return result.stdout;
}
