import { LAUNCH_PRESETS } from '../../data/launch-presets';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { defaultConfig } from '../../helpers/db';
import type { AgentChoice } from '../../pages/settings/installations-page';
import { selectOptions } from '../../pages/settings/settings-window';

const AGENTS: readonly AgentChoice[] = ['Claude', 'Codex', 'Antigravity'];

test.describe('Launch configurations: the page', () => {
  test.use({ agents: ['claude', 'codex', 'agy'] });

  test('CFG-01 · the page per agent with its ready-made configurations, none of them the default',
    cases('CFG-01', 'CFG-02'), async ({ configurations: page }) => {
      await page.open();

      await test.step('CFG-02: each agent\'s presets after "No configuration", which is the default', async () => {
        for (const agent of AGENTS) {
          await page.chooseAgent(agent);
          // The previous agent's table (its "No configuration" row too) shows until the new one replaces it.
          await expect.poll(async () => (await page.rows()).map((row) => row.Name))
            .toEqual(['No configuration', ...LAUNCH_PRESETS[agent].map(([name]) => name)]);
          const rows = await page.rows();
          expect(rows[0]).toMatchObject({ Key: 'none', Name: 'No configuration', IsDefault: true });
          for (const [name, args] of LAUNCH_PRESETS[agent].filter(([, presetArgs]) => presetArgs.length > 0)) {
            expect(rows.find((row) => row.Name === name)?.Arguments).toBe(args);
          }
          expect(rows.filter((row) => row.IsDefault)).toHaveLength(1);
        }
      });

      await test.step('CFG-01: the toolbar, the help, the subscriptions; a sheet\'s check lists what the tray sets itself', async () => {
        await page.chooseAgent('Claude');
        await page.config('none').byId('name').click();
        expect((await page.add.query())?.tooltip).toBe('Add a configuration');
        expect(await page.remove.query()).toMatchObject({ enabled: false, tooltip: 'Remove the configuration' });
        expect(await page.copy.query()).toMatchObject({ enabled: false, tooltip: 'Copy the configuration' });
        expect(await page.edit.query()).toMatchObject({ enabled: false, tooltip: 'Edit the configuration' });
        expect((await page.help.query())?.text).toMatch(/^The radio marks the agent's default/);
        await page.subscription('main').waitFor({ state: 'visible' });
        await page.config('plan').byId('name').click();
        await page.remove.waitFor({ state: 'enabled' });
        await page.edit.click();
        await page.sheet.waitOpen('config');
        await page.sheet.step('Check').click();
        await page.trayVariables.waitFor({ state: 'visible' });
        await page.sheet.dismiss('config');
      });
    });

  test('CFG-09 · the agent\'s default is drafted, saved on OK and named on the launch line', cases('CFG-09'), async ({
    card, configurations: page, sandbox,
  }) => {
    await test.step('Plan as Claude\'s default: drafted, saved on OK, named on the launch line', async () => {
      await page.open();
      await page.draftDefault('Claude', 'plan');
      const choice = await page.subscriptionChoice('main').waitFor({ state: 'visible' });
      expect(selectOptions(choice).find((option) => option.value === choice?.selectedValue)?.text).toBe('Agent default (Plan)');
      await page.apply.waitFor({ state: 'enabled' });
      await page.ok.click();
      await expect.poll(() => defaultConfig(sandbox, 'claude')).toBe('plan');

      await card.open();
      await card.tile('main').click();
      await card.launchName.waitFor({ text: 'Claude · Main · Plan' });
    });

    await test.step('back to none: the column is NULL, the launch line names no configuration', async () => {
      await page.open();
      await page.chooseAgent('Claude');
      await page.config('none').byId('default').click();
      await page.ok.click();
      await expect.poll(() => defaultConfig(sandbox, 'claude')).toBeNull();
      await card.open();
      await card.launchName.waitFor({ text: 'Claude · Main' });
    });
  });
});
