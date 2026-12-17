import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { sharedToolkit } from '../../helpers/db';
import { CLIENT } from '../../services/clients';
import { mainFolders, readSkill, writeSkill } from '../../services/toolkit/toolkit-files';

const PASS = { timeout: 30_000 } as const;

test.describe('Shared toolkit: a new subscription', () => {
  test.skip(!CLIENT.settingsPages.includes('Toolkit'), 'this client has no Toolkit page yet');
  test.use({ agents: ['claude', 'codex'] });

  test('KIT-07 · the Add subscription window connects the new folder, which gets the toolkit without a copy',
    cases('KIT-07'), async ({ addSubscription: wizard, card, sandbox, settings }) => {
      const folders = mainFolders(sandbox);
      writeSkill(folders.claude, 'review', 'Review the diff.');
      await settings.open('Toolkit');
      await settings.toolkit.turnOn();

      await test.step('"+" → Claude: the folder form has Connect to shared toolkit, ticked', async () => {
        await card.open();
        await card.addSubscriptionFor('claude');
        await wizard.waitOpen();
        await wizard.next.click();
        await wizard.waitForStep('Subscription');
        await wizard.toolkit.waitFor({ state: 'visible' });
        expect((await wizard.toolkit.query())?.isChecked).toBe(true);
      });

      await test.step('connected, the skills are not offered for copying; unticked, they are again', async () => {
        // The switch shows once the master's items are read.
        expect(await wizard.seed('claude-skills').query()).toBeNull();
        await wizard.toolkit.click();
        await wizard.seed('claude-skills').waitFor({ state: 'visible' });
        await wizard.toolkit.click();
        await wizard.seed('claude-skills').waitFor({ state: 'detached' });
      });

      await test.step('added connected: the toolkit brings the skills into the new folder', async () => {
        await wizard.addFolder('Team');
        await wizard.skipBrowserProfile();
        await wizard.waitClosed();

        await expect.poll(() => sharedToolkit(sandbox, 'team'), PASS).toBe(true);
        const team = path.join(sandbox.dataDir, 'claude', 'team');
        await expect.poll(() => readSkill(team, 'review'), PASS).toContain('Review the diff.');
        await settings.toolkit.subscription('team').waitFor({ match: { isChecked: true }, timeoutMs: 30_000 });
      });
    });
});
