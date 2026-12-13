import * as fs from 'node:fs';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { ownExecutable } from '../../helpers/platform';

const INSTALL_TIMEOUT_MS = 90_000;
const NEW_SERVER = '+new';

/**
 * The Add subscription window on this computer (docs/testing/windows/04-subscriptions.md SUB-41, SUB-42;
 * docs/remote-agents/ui.md, Add subscription): every agent in "+" and in the tray menu, the machine step and the path
 * it shows, a new server's steps inside the window, and an agent missing here installed from the window.
 */
test.describe('Subscriptions: the Add subscription window', () => {
  test.use({ agents: ['claude'] });

  test('SUB-41 · "+" and the tray menu offer every agent; the window asks for the machine and shows the path',
    cases('SUB-41'), async ({ addSubscription: wizard, app, card }) => {
      await test.step('"+" lists Claude, Codex and Antigravity, installed or not; the window is the agent\'s', async () => {
        await card.open();
        await card.addSubscription.click();
        for (const agent of ['claude', 'codex', 'antigravity']) {
          await card.menuItem(agent).waitFor({ state: 'visible' });
        }
        await card.menuItem('codex').click();
        await wizard.waitOpen();
        expect((await app.windowInfo('add-subscription'))?.title).toBe('Add Codex subscription');
      });

      await test.step('this computer without Codex (chosen) and a new server; the path shows the install', async () => {
        const [local, created] = await wizard.machines();
        expect(local).toMatchObject({
          id: 'local', checked: true, enabled: true, detail: 'Codex is not installed: the next step installs it',
        });
        expect(local.text).toMatch(/^This computer \(.+\)$/);
        expect(created).toMatchObject({
          id: NEW_SERVER, text: 'A new server…', detail: 'A Debian or Ubuntu server set up over SSH, with Codex on it',
        });
        expect(await wizard.path()).toEqual(['Machine', 'Agent', 'Subscription']);
        await wizard.newServer.click();
        expect(await wizard.path())
          .toEqual(['Machine', 'Server', 'HostKey', 'Access', 'Check', 'Install', 'Subscription']);
      });

      await test.step('a new server: Add machine\'s steps under the window\'s header; Back returns to the machine', async () => {
        await wizard.next.click();
        await wizard.waitForStep('Server');
        await wizard.server.address.waitFor({ state: 'visible' });
        await wizard.server.back.click();
        await wizard.waitForStep('Machine');
      });

      await test.step('Cancel closes the window; the tray menu\'s Add subscription opens it for an agent', async () => {
        await wizard.close.click();
        await wizard.waitClosed();
        const add = (await app.tray.menu()).find((item) => item.text === 'Add subscription');
        expect(add?.items?.map((item) => item.text)).toEqual(['Claude…', 'Codex…', 'Antigravity…']);
        await app.tray.invoke(['Add subscription', 'Claude…']);
        await wizard.waitOpen();
        expect((await app.windowInfo('add-subscription'))?.title).toBe('Add Claude subscription');
        expect(await wizard.path()).toEqual(['Machine', 'Subscription']);
        await wizard.close.click();
        await wizard.waitClosed();
      });
    });

  test('SUB-42 · an agent missing here is installed from the window, which goes on to its sign-in once it is found',
    cases('SUB-42'), async ({ addSubscription: wizard, card, hub, sandbox }) => {
      test.setTimeout(150_000);
      await card.open();
      await card.addSubscriptionFor('codex');
      await wizard.waitOpen();
      await wizard.next.click();
      await wizard.waitForStep('Agent');

      await test.step('the methods with the recommended one chosen and the command it runs', async () => {
        await wizard.method('Standalone').waitFor({ state: 'visible', match: { 'model.IsChecked': true } });
        expect((await wizard.method('Standalone').query())?.text).toBe('standalone installer (recommended)');
        await wizard.installIntro.waitFor({ contains: 'Codex is not installed on this computer.' });
        await wizard.installHelp.waitFor({ contains: 'Opens a terminal running: ' });
      });

      await test.step('Install: the CLI installs Codex in a terminal; the window waits, then asks for the sign-in', async () => {
        await wizard.install.click();
        await expect.poll(() => hub.terminalRequests().length).toBe(1);
        expect(hub.terminalRequests()[0].arguments).toEqual(['install', '--agent', 'codex', '--method', 'standalone']);
        await wizard.busy.waitFor({ state: 'visible', contains: 'Waiting for Codex to appear on this computer' });
        await wizard.waitForStep('Subscription', INSTALL_TIMEOUT_MS);
        await wizard.signInIntro.waitFor({ state: 'visible', contains: 'Codex is not signed in on this computer yet' });
        expect(fs.existsSync(ownExecutable(sandbox, 'codex'))).toBe(true);
        expect(await wizard.path()).toEqual(['Machine', 'Agent', 'Subscription']);
      });
    });
});
