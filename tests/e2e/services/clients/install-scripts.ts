import { hubUrlOf, INSTALL_SCRIPTS } from '../../helpers/platform';
import type { AgentName } from '../agents/agent-spec';

/** An agent's install script run the Windows way, as a client shows it: `<powershell> … 'irm <ps1> | iex'`. */
export function powershellScriptCommand(powershell: string, hubUrl: string, agent: AgentName): string {
  return `${powershell} -NoProfile -ExecutionPolicy Bypass -Command 'irm ${hubUrlOf(hubUrl, INSTALL_SCRIPTS[agent].ps1)} | iex'`;
}

/** An agent's install script run the Unix way, as a client shows it: `/bin/sh -c 'curl -fsSL <sh> | <shell>'`. */
export function shellScriptCommand(hubUrl: string, agent: AgentName): string {
  const script = INSTALL_SCRIPTS[agent];
  return `/bin/sh -c 'curl -fsSL ${hubUrlOf(hubUrl, script.sh)} | ${script.runner}'`;
}
