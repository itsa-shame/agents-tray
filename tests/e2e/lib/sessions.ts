import { spawn, type ChildProcess } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import type { AgentName } from './agents';
import type { AgentHandle, Hub } from './hub';
import { nativeClaude, ownExecutable } from './platform';
import { processEnv, type Sandbox } from './sandbox';

/** A project folder under the sandbox's home (`<home>/work/<name>`), made if missing. */
export function workFolder(sandbox: Sandbox, name: string): string {
  const folder = path.join(sandbox.home, 'work', name);
  fs.mkdirSync(folder, { recursive: true });
  return folder;
}

/**
 * An agent a person started in a terminal of their own, not from the tray: the installed command run in `folder`
 * with the sandbox's environment. It registers with the hub like any stand-in; the hub ends it after the test.
 */
export async function startByHand(sandbox: Sandbox, hub: Hub, agent: AgentName, folder: string,
  args: readonly string[] = []): Promise<{ process: ChildProcess; handle: AgentHandle }> {
  const before = hub.agents.filter((known) => known.info.kind === agent).length;
  const program = agent === 'claude' ? nativeClaude(sandbox) : ownExecutable(sandbox, agent);
  const child = spawn(program, [...args], { cwd: folder, env: processEnv(sandbox), stdio: 'ignore', windowsHide: true });
  child.on('error', () => undefined);
  return { process: child, handle: await hub.nthAgent(agent, before) };
}

/**
 * A finished Claude session in `folder`: started by hand, one prompt answered under `title`, then ended. Its transcript
 * stays, so the card lists it under Recent and the history finds it. Returns its session id.
 */
export async function finishedClaudeSession(sandbox: Sandbox, hub: Hub, folder: string, title: string): Promise<string> {
  const { process: child, handle } = await startByHand(sandbox, hub, 'claude', folder);
  await handle.send({ type: 'prompt', text: `Work on ${title}`, reply: 'Done.', workMs: 100, contextTokens: 20_000, title });
  const exited = new Promise<void>((resolve) => {
    if (child.exitCode !== null) resolve();
    else child.once('exit', () => resolve());
  });
  await handle.send({ type: 'exit' });
  await exited;
  return handle.info.sessionId!;
}

/** Whether a process with that id runs (signal 0 checks without sending anything). */
export function isAlive(pid: number): boolean {
  try {
    process.kill(pid, 0);
    return true;
  } catch (error) {
    // EPERM: it runs, under another user.
    return (error as NodeJS.ErrnoException).code === 'EPERM';
  }
}

/** Ends processes a test started, whatever state it left them in. */
export function killQuietly(pids: readonly (number | undefined)[]): void {
  for (const pid of pids) {
    if (pid === undefined) continue;
    try {
      process.kill(pid);
    } catch {
      // Already gone.
    }
  }
}
