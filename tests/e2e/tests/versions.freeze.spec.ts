import * as fs from 'node:fs';
import * as path from 'node:path';
import { runTool } from '../lib/agents';
import type { TrayApp } from '../lib/app';
import { agentVersion } from '../lib/db';
import { expect, test } from '../lib/fixtures';
import type { Hub, SinkRecord } from '../lib/hub';
import { waitForLog } from '../lib/logs';
import { isWindows } from '../lib/paths';
import { userEnvironment } from '../lib/sandbox';
import { type AgentKind, terminalRequests, VersionsPage } from '../lib/versionsPage';

test.describe('Installations: freezing updates', () => {
  test.skip(!isWindows, 'Windows paths and tools; Linux and macOS come with their heads (phase 6).');

  test.describe('Claude installed natively, one version behind', () => {
    test.use({ agents: ['claude@2.0.8'] });

    test('VER-25, VER-26: a freeze writes DISABLE_AUTOUPDATER and Claude\'s updater stops; a thaw lets it update', async ({
      app, hub, sandbox,
    }) => {
      test.setTimeout(150_000);
      const settingsFile = path.join(sandbox.home, '.claude', 'settings.json');
      let page = await openOn(app, 'Claude');
      expect(await page.textOf(page.freezeHelp))
        .toBe(`Writes DISABLE_AUTOUPDATER=1 into ${settingsFile}; switching versions keeps working.`);
      await freeze(page, true);
      await expect.poll(() => readJson(settingsFile).env?.DISABLE_AUTOUPDATER).toBe('1');
      // The rest of the file as before (the status line), and one backup a day.
      expect(readJson(settingsFile).statusLine).toBeDefined();
      expect(fs.readdirSync(path.dirname(settingsFile)).filter((name) => name.startsWith('settings.json.bak-agents-tray-')))
        .toHaveLength(1);
      await expect.poll(() => agentVersion(sandbox, 'claude')?.pinned).toBe('2.0.8');
      await waitForLog(sandbox, 'app', 'versions: claude updates frozen at 2.0.8');

      // Frozen: a new session does not look for an update.
      const frozen = await startFromCard(app, hub, 'main');
      expect(frozen.info.updatedTo ?? null).toBeNull();
      expect(updateChecks(hub)).toHaveLength(0);
      await frozen.send({ type: 'exit' });

      // VER-26: thawed, the key goes (other env keys would stay) and the pin with it.
      page = await openOn(app, 'Claude');
      await freeze(page, false);
      await expect.poll(() => readJson(settingsFile).env?.DISABLE_AUTOUPDATER ?? null).toBeNull();
      await expect.poll(() => agentVersion(sandbox, 'claude')?.pinned ?? null).toBeNull();
      await waitForLog(sandbox, 'app', 'versions: claude updates thawed');

      // Thawed: the next session finds 2.1.0 and installs it the way `claude install` does.
      const thawed = await startFromCard(app, hub, 'main', 1);
      expect(thawed.info.updatedTo).toBe('2.1.0');
      expect(updateChecks(hub)).toHaveLength(1);
      await thawed.send({ type: 'exit' });
      page = await openOn(app, 'Claude');
      await page.waitForRow({ Executable: path.join(sandbox.home, '.local', 'bin', 'claude.exe'), Version: '2.1.0' }, 20_000);
    });
  });

  test.describe('Codex installed by its own installer', () => {
    test.use({ agents: ['codex'] });

    test('VER-27: a freeze turns off the update check in config.toml, and Codex no longer checks', async ({
      app, hub, sandbox,
    }) => {
      const config = path.join(sandbox.home, '.codex', 'config.toml');
      let page = await openOn(app, 'Codex');
      expect(await page.textOf(page.freezeHelp)).toBe(
        'Turns off the update check in config.toml of every Codex folder (1) and the app-server daemon\'s own updater.');
      await freeze(page, true);
      await expect.poll(() => readText(config)).toMatch(/^check_for_update_on_startup = false$/m);

      const codex = await startFromCard(app, hub, 'codex');
      await codex.send({ type: 'prompt', text: 'Hello', workMs: 300 });
      expect(hub.net('api.github.com', '/repos/openai/codex/releases/latest')).toHaveLength(0);
      await codex.send({ type: 'exit' });

      page = await openOn(app, 'Codex');
      await freeze(page, false);
      await expect.poll(() => readText(config)).not.toMatch(/check_for_update_on_startup/);
    });
  });

  test.describe('the Antigravity CLI installed by its script', () => {
    test.use({ agents: ['agy'] });

    test('VER-28, VER-29: a freeze sets AGY_CLI_DISABLE_AUTO_UPDATE for the user and for agents the tray starts', async ({
      app, hub, sandbox,
    }) => {
      let page = await openOn(app, 'Antigravity');
      expect(await page.textOf(page.freezeHelp)).toBe(
        `Sets AGY_CLI_DISABLE_AUTO_UPDATE=true in ${sandbox.userEnvironmentFile} and for every agent the tray starts.`);
      await freeze(page, true);
      await expect.poll(() => userEnvironment(sandbox).AGY_CLI_DISABLE_AUTO_UPDATE).toBe('true');
      await expect.poll(() => agentVersion(sandbox, 'antigravity')?.pinned).toBe('1.5.18');

      // VER-29: the app started before the freeze, yet the agy it starts gets the variable: no updater look.
      const agy = await startFromCard(app, hub, 'antigravity');
      expect(manifestChecksByAgents(hub)).toHaveLength(0);
      await agy.send({ type: 'exit' });

      page = await openOn(app, 'Antigravity');
      await freeze(page, false);
      await expect.poll(() => userEnvironment(sandbox).AGY_CLI_DISABLE_AUTO_UPDATE ?? null).toBeNull();
      await expect.poll(() => agentVersion(sandbox, 'antigravity')?.pinned ?? null).toBeNull();
    });
  });

  test.describe('Codex installed with npm', () => {
    test.use({ agents: ['codex:npm@0.171.0'] });

    test('VER-33: a frozen agent that moved on anyway: Keep the new version, or switch back to the frozen one', async ({
      app, hub, sandbox,
    }) => {
      test.setTimeout(150_000);
      const shim = path.join(sandbox.appData, 'npm', 'codex.cmd');
      const page = await openOn(app, 'Codex');
      await freeze(page, true);
      await expect.poll(() => agentVersion(sandbox, 'codex')?.pinned).toBe('0.171.0');

      // Step 1: moved by hand in a terminal of one's own; the open page warns.
      const reopened = await openOn(app, 'Codex');
      await runTool(sandbox, 'npm', ['install', '--global', '@openai/codex@0.172.0']);
      await reopened.driftText.waitFor({ state: 'visible', text: 'Frozen at 0.171.0, but 0.172.0 is installed now.', timeoutMs: 20_000 });
      await reopened.switchBack.waitFor({ state: 'visible', text: 'Switch back to 0.171.0' });
      await reopened.keep.waitFor({ state: 'visible', text: 'Keep 0.172.0' });

      // Keep saves at once, without OK.
      await reopened.keep.click();
      await expect.poll(() => agentVersion(sandbox, 'codex')?.pinned).toBe('0.172.0');
      await reopened.drift.waitFor({ state: 'hidden' });

      // Step 2: moved again; Switch back runs the switch to the frozen version in a terminal.
      await runTool(sandbox, 'npm', ['install', '--global', '@openai/codex@0.171.0']);
      await reopened.driftText.waitFor({ state: 'visible', text: 'Frozen at 0.172.0, but 0.171.0 is installed now.', timeoutMs: 20_000 });
      await reopened.switchBack.click();
      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      expect(terminalRequests(hub)[0].arguments).toEqual(['switch', '--agent', 'codex', '--install', shim, '--to', '0.172.0']);
      await reopened.waitForRow({ Executable: shim, Version: '0.172.0' }, 30_000);
      await reopened.drift.waitFor({ state: 'hidden' });
    });
  });
});

/** Opens Settings › Installations on an agent. */
async function openOn(app: TrayApp, agent: AgentKind): Promise<VersionsPage> {
  const page = await VersionsPage.open(app);
  await page.chooseAgent(agent);
  await page.freeze.waitFor({ state: 'enabled' });
  return page;
}

/** Ticks or unticks Freeze updates (drafted: Apply turns on), then OK. */
async function freeze(page: VersionsPage, frozen: boolean): Promise<void> {
  await page.freeze.waitFor({ match: { isChecked: !frozen } });
  await page.freeze.click();
  await page.freeze.waitFor({ match: { isChecked: frozen } });
  await page.apply.waitFor({ state: 'enabled' });
  await page.ok.click();
}

/** New agent on a subscription's tile; the agent that registers (the n-th of its kind). */
async function startFromCard(app: TrayApp, hub: Hub, tile: string, earlier = 0) {
  await app.tray.activate();
  const card = await app.waitForWindow('card');
  await card.byId(`tile:${tile}`).click();
  await card.byId('card-new-agent').click();
  const kind = tile === 'main' ? 'claude' : tile === 'codex' ? 'codex' : 'agy';
  await expect.poll(() => hub.agents.filter((agent) => agent.info.kind === kind).length, { timeout: 30_000 })
    .toBe(earlier + 1);
  return hub.agents.filter((agent) => agent.info.kind === kind)[earlier];
}

/** Claude's updater asking the release bucket for the latest version (the installs here name their version). */
function updateChecks(hub: Hub): SinkRecord[] {
  return hub.net('downloads.claude.ai', '/claude-code-releases/latest');
}

/** The Antigravity CLI's updater looking at its manifest (the app's own feed reads it too, with another user agent). */
function manifestChecksByAgents(hub: Hub): SinkRecord[] {
  return hub.net().filter((record) => record.host?.endsWith('.run.app') &&
    (record.headers['user-agent'] ?? '').startsWith('sandbox-emulator'));
}

function readJson(file: string): { env?: Record<string, string>; [key: string]: unknown } {
  return fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : {};
}

function readText(file: string): string {
  return fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '';
}
