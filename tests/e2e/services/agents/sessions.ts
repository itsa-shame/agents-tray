import { spawn, type ChildProcess } from 'node:child_process';
import { nativeClaude, ownExecutable } from '../../helpers/platform';
import type { AgentHandle } from '../hub/agent-handle';
import type { Hub } from '../hub/hub';
import { processEnv } from '../sandbox/environment';
import type { Sandbox } from '../sandbox/sandbox';
import type { AgentName } from './agent-spec';

/** A finished session's prompt: a short turn under the title the agent names it by. */
const FINISHED_TURN = { reply: 'Done.', workMs: 100, contextTokens: 20_000 } as const;

/**
 * An agent a person started in a terminal of their own, not from the tray: the installed command run in `folder`
 * with the sandbox's environment. It registers with the hub like any stand-in; the hub ends it after the test.
 */
export async function startByHand(sandbox: Sandbox, hub: Hub, agent: AgentName, folder: string,
  args: readonly string[] = []): Promise<{ process: ChildProcess; handle: AgentHandle }> {
  const before = hub.agentsOf(agent).length;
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
  await handle.send({ type: 'prompt', text: `Work on ${title}`, title, ...FINISHED_TURN });
  const exited = new Promise<void>((resolve) => {
    if (child.exitCode !== null) resolve();
    else child.once('exit', () => resolve());
  });
  await handle.send({ type: 'exit' });
  await exited;
  return handle.info.sessionId!;
}
