import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { browserProfile } from '../../helpers/db';
import { isWindows } from '../../helpers/paths';

const CLAUDE_EXTENSION = 'fcoeoabgfenejglbffodgkkbkcdhcgfn';
const SINK_TIMEOUT_MS = 10_000;

/** The browser stand-in's command lines (its `browser` sink), oldest first. */
function browserArgs(hub: { sink(kind: string): Array<{ body: unknown }> }): string[][] {
  return hub.sink('browser').map((record) => (record.body as { args: string[] }).args);
}

test.describe('Subscriptions: a browser profile per subscription', () => {
  test.use({ agents: ['claude'] });

  test('SUB-46 · a subscription\'s browser profile is chosen in the settings, opened by the tray and turns Claude in Chrome on',
    cases('SUB-46'), async ({ addSubscription: wizard, api, card, hub, sandbox, subscriptions }) => {
      test.skip(!isWindows, 'The browser stand-in plays Chrome on Windows so far (docs/chrome-profiles/PLAN.md).');
      // Chrome's own files as it leaves them: two profiles, the extension in the second.
      const userData = path.join(sandbox.localAppData, 'Google', 'Chrome', 'User Data');
      fs.mkdirSync(path.join(userData, 'Profile 2', 'Extensions', CLAUDE_EXTENSION), { recursive: true });
      fs.writeFileSync(path.join(userData, 'Local State'), JSON.stringify({
        profile: { info_cache: { Default: { name: 'Personal' }, 'Profile 2': { name: 'Work' } } },
      }));
      await api.call('subscriptions.addWithFolder', { agent: 'claude', name: 'Work', items: [] });
      await subscriptions.open();
      await subscriptions.chooseAgent('Claude');
      const browser = subscriptions.subscription.browser;

      await test.step('the subscription\'s sheet has no profile yet; the help names Claude in Chrome', async () => {
        await subscriptions.openSubscription('work');
        await browser.section.waitFor({ state: 'visible' });
        await browser.profile.waitFor({ match: { selectedValue: '' } });
        await browser.open.waitFor({ state: 'disabled' });
        await browser.create.waitFor({ state: 'enabled' });
        await browser.help.waitFor({ contains: 'CLAUDE_CODE_ENABLE_CFC' });
      });

      await test.step('choosing the Work profile is drafted and OK saves it', async () => {
        await browser.choose('chrome/Profile 2');
        await browser.open.waitFor({ state: 'enabled' });
        await subscriptions.subscription.saveAndClose();
        await subscriptions.ok.click();
        await expect.poll(() => browserProfile(sandbox, 'work')).toEqual({ browser: 'chrome', folder: 'Profile 2' });
      });

      await test.step('Open browser starts Chrome on the profile', async () => {
        await subscriptions.open();
        await subscriptions.chooseAgent('Claude');
        await subscriptions.openSubscription('work');
        await browser.profile.waitFor({ match: { selectedValue: 'chrome/Profile 2' } });
        await browser.open.click();
        await expect.poll(() => browserArgs(hub), { timeout: SINK_TIMEOUT_MS })
          .toEqual([['--profile-directory=Profile 2']]);
      });

      await test.step('New profile opens AgentsToolkit-work on the extension\'s page and drafts it', async () => {
        await browser.create.click();
        await expect.poll(() => browserArgs(hub).length, { timeout: SINK_TIMEOUT_MS }).toBe(2);
        expect(browserArgs(hub)[1]).toEqual([
          '--profile-directory=AgentsToolkit-work', `https://chromewebstore.google.com/detail/${CLAUDE_EXTENSION}`,
        ]);
        await browser.profile.waitFor({ match: { selectedValue: 'chrome/AgentsToolkit-work' } });
        await subscriptions.sheet.dismiss('subscription');
        await subscriptions.settings.cancel.click();
        expect(browserProfile(sandbox, 'work')).toEqual({ browser: 'chrome', folder: 'Profile 2' });
      });


      await test.step('New agent on "Work" runs Claude with Claude in Chrome on', async () => {
        await card.open();
        await card.newAgentOn('work');
        const claude = await hub.waitForAgent('claude');
        expect(claude.info.account).toBe('work');
        expect(claude.info.env?.CLAUDE_CODE_ENABLE_CFC).toBe('1');
        await claude.send({ type: 'exit' });
      });

      await test.step('the Add subscription window ends with the profile of a subscription added here; Done saves it', async () => {
        await card.open();
        await card.addSubscriptionFor('claude');
        await wizard.waitOpen();
        await wizard.next.click();
        await wizard.waitForStep('Subscription');
        await wizard.folderName.waitFor({ state: 'visible' });
        await wizard.addFolder('Team');
        await wizard.browserForm.waitFor({ state: 'visible' });
        await wizard.browserProfile.select('chrome/Default');
        await wizard.browserProfile.waitFor({ match: { selectedValue: 'chrome/Default' } });
        await wizard.add.click();
        await wizard.waitClosed();
        await expect.poll(() => browserProfile(sandbox, 'team')).toEqual({ browser: 'chrome', folder: 'Default' });
      });
    });
});
