import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { selectOptions } from '../../pages/settings/settings-window';

const SIGN_IN_TIMEOUT_MS = 30_000;
const DEFAULT_HELP = 'The marked one is the default: the tray menu, Resume and the tile selected when the card opens use it.';

test.describe('Subscriptions: the settings page', () => {
  test.use({ agents: ['claude', 'codex'] });

  test('SUB-33 · the subscriptions page lists the agent\'s subscriptions with their default, plan and actions',
    cases('SUB-33', 'SUB-36'), async ({ subscriptions }) => {
      await subscriptions.open();
      const agent = await subscriptions.agent.waitFor({ state: 'visible' });
      expect(selectOptions(agent).map((option) => option.value)).toEqual(['Claude', 'Codex']);
      await subscriptions.chooseAgent('Claude');

      await test.step('SUB-36: a second Claude subscription through the Add subscription window', async () => {
        expect((await subscriptions.add.query())?.tooltip).toBe('Add Claude subscription');
        await subscriptions.add.click();
        await subscriptions.folderForm.open();
        await subscriptions.folderForm.add('Work');
        await subscriptions.row('work').waitFor({ state: 'visible', timeoutMs: 15_000 });
      });

      await test.step('SUB-33: the rows, the default, the plan and the help', async () => {
        const rows = await subscriptions.rows();
        expect(rows.map((row) => row.id)).toEqual(['subscription:main', 'subscription:work']);
        expect(rows.map((row) => row.IsDefault)).toEqual([true, false]);
        expect(rows[1]).toMatchObject({ Name: 'Work' });
        // Its own sign-in (the stand-in's claude auth login) gives it its plan.
        await expect.poll(async () => (await subscriptions.rows())[1]?.Plan, { timeout: SIGN_IN_TIMEOUT_MS }).toBe('Max');
        expect((await subscriptions.help.query())?.text).toBe(DEFAULT_HELP);
      });

      await test.step('SUB-33: the main one cannot be removed; the other one can', async () => {
        await subscriptions.selectRow('main');
        expect(await subscriptions.remove.query()).toMatchObject({ enabled: false, tooltip: 'Remove' });
        await subscriptions.selectRow('work');
        await subscriptions.remove.waitFor({ state: 'enabled' });
        expect((await subscriptions.edit.query())?.tooltip).toBe('Edit subscription…');

        await subscriptions.chooseAgent('Codex');
        await subscriptions.row('codex').waitFor({ state: 'visible' });
      });
    });
});
