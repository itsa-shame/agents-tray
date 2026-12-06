import * as fs from 'node:fs';
import * as path from 'node:path';
import { isWindows } from '../../helpers/paths';
import { ownBinFolder } from '../../helpers/platform';
import type { Hub } from '../hub/hub';
import { installStatusLine, runInstallScript, runTool } from '../sandbox/commands';
import { addToUserPath } from '../sandbox/environment';
import type { Sandbox } from '../sandbox/sandbox';
import { installShellTools } from '../sandbox/shell-tools';
import { type AgentName, type AgentSpec, normalise, PACKAGES } from './agent-spec';

/** Installs the named agents (and the terminal they start in) before the app starts; `signedOut` ones are not signed in. */
export async function installAgents(sandbox: Sandbox, hub: Hub, specs: readonly AgentSpec[],
  signedOut: readonly AgentName[] = []): Promise<void> {
  installShellTools(sandbox);
  for (const spec of specs) await installAgent(sandbox, hub, spec, !signedOut.includes(normalise(spec).agent));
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
    case 'codex':
      if (signedIn) signInCodex(sandbox);
      break;
    case 'agy':
      if (signedIn) signInAgy(sandbox);
      else fs.mkdirSync(path.dirname(agyTokenFile(sandbox)), { recursive: true });
      await installStatusLine(sandbox, 'antigravity');
      break;
  }
}

/** Codex's main sign-in as `codex login` with ChatGPT leaves it: `~/.codex/auth.json`. */
function signInCodex(sandbox: Sandbox): void {
  const auth = path.join(sandbox.home, '.codex', 'auth.json');
  if (fs.existsSync(auth)) return;
  fs.mkdirSync(path.dirname(auth), { recursive: true });
  fs.writeFileSync(auth, JSON.stringify({
    auth_mode: 'chatgpt',
    OPENAI_API_KEY: null,
    tokens: { id_token: 'emulated', access_token: 'emulated', refresh_token: 'emulated', account_id: 'emulated-account' },
    last_refresh: new Date().toISOString(),
  }, null, 2));
}

/** The Antigravity CLI's main sign-in: its token file. */
function signInAgy(sandbox: Sandbox): void {
  const token = agyTokenFile(sandbox);
  fs.mkdirSync(path.dirname(token), { recursive: true });
  fs.writeFileSync(token, JSON.stringify({ access_token: 'emulated', token_type: 'Bearer', expiry: '2099-01-01T00:00:00Z' }));
}

/** Where the Antigravity CLI keeps its main sign-in (a file token, as with SSH_CONNECTION set). */
export function agyTokenFile(sandbox: Sandbox): string {
  return path.join(sandbox.home, '.gemini', 'antigravity-cli', 'antigravity-oauth-token');
}
