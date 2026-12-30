import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { agentVersion } from '../../helpers/db';
import { readJson, readText } from '../../helpers/files';
import { waitForLog } from '../../helpers/logs';
import { nativeClaude, npmShim } from '../../helpers/platform';
import type { CardWindow, TileId } from '../../pages/card/card-window';
import type { AgentHandle } from '../../services/hub/agent-handle';
import type { Hub } from '../../services/hub/hub';
import type { AgentKind, SinkRecord } from '../../services/hub/types';
import { runTool } from '../../services/sandbox/commands';
import { userEnvironment } from '../../services/sandbox/environment';

/** Claude Code's settings.json as far as a freeze touches it. */
interface ClaudeSettings {
  readonly env: Record<string, string>;
  readonly statusLine: unknown;
}

const AGENT_TIMEOUT_MS = 30_000;
const DRIFT_TIMEOUT_MS = 20_000;
const RESCAN_TIMEOUT_MS = 30_000;
/** Each of these tests starts agents, switches and restarts the page several times. */
const LONG_TEST_MS = 150_000;

/** The agent each main tile starts. */
const KIND_OF: Readonly<Record<string, AgentKind>> = { main: 'claude', codex: 'codex', antigravity: 'agy' };

/** New agent on a subscription's tile; the agent that registers (the `earlier`-th of its kind, 0 for the first). */
async function startFromCard(card: CardWindow, hub: Hub, tile: TileId, earlier = 0): Promise<AgentHandle> {
  const kind = KIND_OF[tile];
  await card.open();
  await card.newAgentOn(tile);
  await expect.poll(() => hub.agentsOf(kind).length, { timeout: AGENT_TIMEOUT_MS }).toBe(earlier + 1);
  return hub.agentsOf(kind)[earlier];
}

/** Claude's updater asking the release bucket for the latest version (the installs here name their version). */
function claudeUpdateChecks(hub: Hub): SinkRecord[] {
  return hub.net('downloads.claude.ai', '/claude-code-releases/latest');
}

/** The Antigravity CLI's updater looking at its manifest (the app's own feed reads it too, with another user agent). */
function agyUpdateChecks(hub: Hub): SinkRecord[] {
  return hub.net().filter((record) => record.host?.endsWith('.run.app') &&
    (record.headers['user-agent'] ?? '').startsWith('sandbox-emulator'));
}

test.describe('Installations: freezing updates', () => {

  test.describe('Claude installed natively, one version behind', () => {
    test.use({ agents: ['claude@2.0.8'] });

    test('VER-25 · a freeze writes DISABLE_AUTOUPDATER and Claude\'s updater stops; a thaw lets it update',
      cases('VER-25', 'VER-26'), async ({ card, hub, installations: page, sandbox }) => {
        test.setTimeout(LONG_TEST_MS);
        const settingsFile = path.join(sandbox.home, '.claude', 'settings.json');
        const settings = () => readJson<ClaudeSettings>(settingsFile);

        await test.step('VER-25: the freeze writes the key, keeps the rest of the file and pins the version', async () => {
          await page.openOn('Claude');
          expect(await page.textOf(page.freezeHelp))
            .toBe(`Writes DISABLE_AUTOUPDATER=1 into ${settingsFile}; switching versions keeps working.`);
          await page.setFrozen(true);
          await expect.poll(() => settings().env?.DISABLE_AUTOUPDATER).toBe('1');
          // The rest of the file as before (the status line), and one backup a day.
          expect(settings().statusLine).toBeDefined();
          expect(fs.readdirSync(path.dirname(settingsFile)).filter((name) => name.startsWith('settings.json.bak-agents-toolkit-')))
            .toHaveLength(1);
          await expect.poll(() => agentVersion(sandbox, 'claude')?.pinned).toBe('2.0.8');
          await waitForLog(sandbox, 'app', 'versions: claude updates frozen at 2.0.8');
        });

        await test.step('VER-25: frozen, a new session does not look for an update', async () => {
          const frozen = await startFromCard(card, hub, 'main');
          expect(frozen.info.updatedTo ?? null).toBeNull();
          expect(claudeUpdateChecks(hub)).toHaveLength(0);
          await frozen.send({ type: 'exit' });
        });

        await test.step('VER-26: thawed, the key goes (other env keys would stay) and the pin with it', async () => {
          await page.openOn('Claude');
          await page.setFrozen(false);
          await expect.poll(() => settings().env?.DISABLE_AUTOUPDATER ?? null).toBeNull();
          await expect.poll(() => agentVersion(sandbox, 'claude')?.pinned ?? null).toBeNull();
          await waitForLog(sandbox, 'app', 'versions: claude updates thawed');
        });

        await test.step('VER-26: thawed, the next session finds 2.1.0 and installs it as claude install does', async () => {
          const thawed = await startFromCard(card, hub, 'main', 1);
          expect(thawed.info.updatedTo).toBe('2.1.0');
          expect(claudeUpdateChecks(hub)).toHaveLength(1);
          await thawed.send({ type: 'exit' });
          await page.openOn('Claude');
          await page.waitForRow({ Executable: nativeClaude(sandbox), Version: '2.1.0' }, 20_000);
        });
      });
  });

  test.describe('Codex installed by its own installer', () => {
    test.use({ agents: ['codex'] });

    test('VER-27 · a freeze turns off the update check in config.toml, and Codex no longer checks', cases('VER-27'), async ({
      card, hub, installations: page, sandbox,
    }) => {
      const config = path.join(sandbox.home, '.codex', 'config.toml');

      await test.step('the freeze writes check_for_update_on_startup = false; Codex no longer checks', async () => {
        await page.openOn('Codex');
        expect(await page.textOf(page.freezeHelp)).toBe(
          'Turns off the update check in config.toml of every Codex folder (1) and the app-server daemon\'s own updater.');
        await page.setFrozen(true);
        await expect.poll(() => readText(config)).toMatch(/^check_for_update_on_startup = false$/m);

        const codex = await startFromCard(card, hub, 'codex');
        await codex.send({ type: 'prompt', text: 'Hello', workMs: 300 });
        expect(hub.net('api.github.com', '/repos/openai/codex/releases/latest')).toHaveLength(0);
        await codex.send({ type: 'exit' });
      });

      await test.step('the thaw takes the line out again', async () => {
        await page.openOn('Codex');
        await page.setFrozen(false);
        await expect.poll(() => readText(config)).not.toMatch(/check_for_update_on_startup/);
      });
    });
  });

  test.describe('the Antigravity CLI installed by its script', () => {
    test.use({ agents: ['agy'] });

    test('VER-28 · a freeze sets AGY_CLI_DISABLE_AUTO_UPDATE for the user and for agents the tray starts',
      cases('VER-28', 'VER-29'), async ({ card, hub, installations: page, sandbox }) => {
        await test.step('VER-28: the freeze sets the user\'s variable and pins the build', async () => {
          await page.openOn('Antigravity');
          expect(await page.textOf(page.freezeHelp)).toBe(
            `Sets AGY_CLI_DISABLE_AUTO_UPDATE=true in ${sandbox.userEnvironmentFile} and for every agent the tray starts.`);
          await page.setFrozen(true);
          await expect.poll(() => userEnvironment(sandbox).AGY_CLI_DISABLE_AUTO_UPDATE).toBe('true');
          await expect.poll(() => agentVersion(sandbox, 'antigravity')?.pinned).toBe('1.5.18');
        });

        await test.step('VER-29: the app started before the freeze, yet the agy it starts gets the variable', async () => {
          const agy = await startFromCard(card, hub, 'antigravity');
          expect(agyUpdateChecks(hub)).toHaveLength(0);
          await agy.send({ type: 'exit' });
        });

        await test.step('VER-28: the thaw removes the variable and the pin', async () => {
          await page.openOn('Antigravity');
          await page.setFrozen(false);
          await expect.poll(() => userEnvironment(sandbox).AGY_CLI_DISABLE_AUTO_UPDATE ?? null).toBeNull();
          await expect.poll(() => agentVersion(sandbox, 'antigravity')?.pinned ?? null).toBeNull();
        });
      });
  });

  test.describe('Codex installed with npm', () => {
    test.use({ agents: ['codex:npm@0.171.0'] });

    test('VER-33 · a frozen agent that moved on anyway: Keep the new version, or switch back to the frozen one',
      cases('VER-33'), async ({ hub, installations: page, sandbox }) => {
        test.setTimeout(LONG_TEST_MS);
        const shim = npmShim(sandbox, 'codex');
        await page.openOn('Codex');
        await page.setFrozen(true);
        await expect.poll(() => agentVersion(sandbox, 'codex')?.pinned).toBe('0.171.0');
        await page.openOn('Codex');

        await test.step('Step 1: moved by hand in a terminal of one\'s own; the open page warns; Keep saves at once', async () => {
          await runTool(sandbox, 'npm', ['install', '--global', '@openai/codex@0.172.0']);
          await page.driftText.waitFor({ state: 'visible', text: 'Frozen at 0.171.0, but 0.172.0 is installed now.',
            timeoutMs: DRIFT_TIMEOUT_MS });
          await page.switchBack.waitFor({ state: 'visible', text: 'Switch back to 0.171.0' });
          await page.keep.waitFor({ state: 'visible', text: 'Keep 0.172.0' });
          await page.keep.click();
          await expect.poll(() => agentVersion(sandbox, 'codex')?.pinned).toBe('0.172.0');
          await page.drift.waitFor({ state: 'hidden' });
        });

        await test.step('Step 2: moved again; Switch back runs the switch to the frozen version in a terminal', async () => {
          await runTool(sandbox, 'npm', ['install', '--global', '@openai/codex@0.171.0']);
          await page.driftText.waitFor({ state: 'visible', text: 'Frozen at 0.172.0, but 0.171.0 is installed now.',
            timeoutMs: DRIFT_TIMEOUT_MS });
          await page.switchBack.click();
          await expect.poll(() => hub.terminalRequests().length).toBe(1);
          expect(hub.terminalRequests()[0].arguments).toEqual(['switch', '--agent', 'codex', '--install', shim, '--to', '0.172.0']);
          await page.waitForRow({ Executable: shim, Version: '0.172.0' }, RESCAN_TIMEOUT_MS);
          await page.drift.waitFor({ state: 'hidden' });
        });
      });
  });
});
