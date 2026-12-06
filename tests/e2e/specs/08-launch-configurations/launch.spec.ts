import * as path from 'node:path';
import { setupToken } from '../../data/claude';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { defaultConfig } from '../../helpers/db';
import { isMac, isWindows } from '../../helpers/paths';
import { runArguments } from '../../helpers/platform';
import { eventually } from '../../helpers/wait';
import { selectOptions } from '../../pages/settings/settings-window';

const TILE_TIMEOUT_MS = 20_000;

/** Whether `items` holds `part` in a row, in order. */
function inOrder(items: readonly string[] | undefined, part: readonly string[]): boolean {
  const list = items ?? [];
  return list.some((_, start) => part.every((item, offset) => list[start + offset] === item));
}

test.describe('Launch configurations: a new agent', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('CFG-27 · a new agent starts with the configuration\'s flags and variables', cases('CFG-27'), async ({
    card, configurations: page, hub, sandbox,
  }) => {
    const copy = await test.step('a copy of Plan with a variable, made the agent\'s default', async () => {
      await page.open();
      await page.chooseAgent('Claude');
      await page.newConfig.select('plan');
      const made = await eventually(async () => (await page.rows()).find((row) => row.Name === 'Plan (2)'), { intervalMs: 250 });
      await page.addVariable.select('DISABLE_TELEMETRY');
      await page.variable('DISABLE_TELEMETRY').fill('1');
      await page.rowOf(made).byId('default').click();
      await page.ok.click();
      await expect.poll(() => defaultConfig(sandbox, 'claude')).toBe(made.Key);
      return made;
    });

    await test.step('New agent: the terminal names the configuration; the agent gets its flags and variables', async () => {
      await card.open();
      await card.newAgentOn('main');
      const claude = await hub.waitForAgent('claude');
      expect(hub.terminalRequests()[0].arguments)
        .toEqual(runArguments(sandbox.home, '--account', 'main', '--config', copy.Key));
      expect(claude.info.args).toEqual(expect.arrayContaining(['--permission-mode', 'plan']));
      expect(claude.info.env).toMatchObject({ DISABLE_TELEMETRY: '1', AGENTS_TRAY_ACCOUNT: 'main' });
      // The variable took effect: Claude sends no telemetry with DISABLE_TELEMETRY set.
      expect(hub.net('api.anthropic.com', '/api/event_logging')).toHaveLength(0);
      await claude.send({ type: 'exit' });
    });
  });

  test('CFG-28 · each agent gets its flags in its own place; a sign-in never uses a configuration',
    cases('CFG-28', 'CFG-30'), async ({ card, configurations, hub, sandbox, subscriptions }) => {
      test.fixme(!isWindows && !isMac, 'KNOWN-ISSUES L13: picking an Antigravity configuration hangs the GTK head.');

      await test.step('each agent\'s default drafted and saved at once', async () => {
        await configurations.open();
        await configurations.draftDefault('Codex', 'web-search');
        await configurations.draftDefault('Antigravity', 'plan');
        await configurations.draftDefault('Claude', 'plan');
        await configurations.ok.click();
        await expect.poll(() => [defaultConfig(sandbox, 'codex'), defaultConfig(sandbox, 'antigravity'),
          defaultConfig(sandbox, 'claude')]).toEqual(['web-search', 'plan', 'plan']);
      });

      await test.step('CFG-30: a second Antigravity subscription\'s sign-in runs agy without the configuration', async () => {
        await subscriptions.open();
        await subscriptions.chooseAgent('Antigravity');
        await subscriptions.add.click();
        await subscriptions.folderForm.add('Second');
        const signIn = await hub.nthAgent('agy', 0);
        expect(signIn.info.args).not.toContain('--mode');
        await signIn.send({ type: 'exit' });
        await subscriptions.ok.click();
      });

      await test.step('CFG-28: Antigravity: agy --gemini_dir=<folder> --mode plan', async () => {
        const folder = path.join(sandbox.dataDir, 'agy', 'second');
        await card.open();
        await card.tile('second').waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });
        await card.newAgentOn('second');
        const agy = await hub.nthAgent('agy', 1);
        expect(inOrder(agy.info.args, [`--gemini_dir=${folder}`, '--mode', 'plan'])).toBe(true);
        await agy.send({ type: 'exit' });
      });

      await test.step('CFG-28: Claude: a session resumed from Recent runs claude --resume <id> --permission-mode plan', async () => {
        await card.newAgentOn('main');
        const claude = await hub.nthAgent('claude', 0);
        await claude.send({ type: 'prompt', text: 'Explain the build', reply: 'It builds.', title: 'Explaining the build' });
        await claude.send({ type: 'exit' });
        const row = card.recent(claude.info.sessionId!);
        await row.waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });
        await row.byId('resume').click();
        const resumed = await hub.nthAgent('claude', 1);
        expect(inOrder(resumed.info.args, ['--resume', claude.info.sessionId!, '--permission-mode', 'plan'])).toBe(true);
        await resumed.send({ type: 'exit' });
      });

      await test.step('CFG-28: Codex: codex resume --search <id>, the flags between resume and the id', async () => {
        await card.newAgentOn('codex');
        const codex = await hub.nthAgent('codex', 0);
        await codex.send({ type: 'prompt', text: 'List the tests', reply: 'Three tests.' });
        await codex.send({ type: 'exit' });
        const row = card.recent(codex.info.sessionId!);
        await row.waitFor({ state: 'visible', timeoutMs: TILE_TIMEOUT_MS });
        await row.byId('resume').click();
        const resumed = await hub.nthAgent('codex', 1);
        expect(inOrder(resumed.info.args, ['resume', '--search', codex.info.sessionId!])).toBe(true);
        await resumed.send({ type: 'exit' });
      });
    });
});

test.describe('Launch configurations: a subscription\'s own choice', () => {
  test.use({ agents: ['claude'] });

  test('CFG-29 · the subscription\'s choice wins over the agent\'s default', cases('CFG-29'), async ({
    card, configurations: page, hub, sandbox,
  }) => {
    await test.step('a second subscription, "Work", from a setup token', async () => {
      await card.open();
      await card.addSubscriptionFor('claude');
      await card.addForm.add('Work', setupToken());
      await card.tile('work').waitFor({ state: 'visible', timeoutMs: 15_000 });
    });

    await test.step('Claude\'s default Plan; Work set to No configuration', async () => {
      await page.open();
      await page.draftDefault('Claude', 'plan');
      const choice = await page.subscriptionChoice('work').waitFor({ state: 'visible' });
      const none = selectOptions(choice).find((option) => option.text === 'No configuration');
      await page.subscriptionChoice('work').select(none!.value);
      await page.ok.click();
      await expect.poll(() => defaultConfig(sandbox, 'claude')).toBe('plan');
    });

    await test.step('the main tile runs Plan; Work runs none', async () => {
      await card.open();
      await card.newAgentOn('main');
      const main = await hub.nthAgent('claude', 0);
      expect(hub.terminalRequests()[0].arguments).toEqual(runArguments(sandbox.home, '--account', 'main', '--config', 'plan'));
      expect(inOrder(main.info.args, ['--permission-mode', 'plan'])).toBe(true);
      await main.send({ type: 'exit' });

      await card.newAgentOn('work');
      const work = await hub.nthAgent('claude', 1);
      expect(hub.terminalRequests()[1].arguments).toEqual(runArguments(sandbox.home, '--account', 'work'));
      expect(work.info.args).not.toContain('--permission-mode');
      await work.send({ type: 'exit' });
    });
  });
});
