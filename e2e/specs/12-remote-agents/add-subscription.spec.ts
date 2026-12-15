import { setupToken } from '../../data/claude';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { PLAYED_BACKEND } from '../../services/remote/fake-server';
import { addMachine, SETUP_PASSWORD, SETUP_USER } from '../../services/remote/remote-api';
import { writeUserKey } from '../../services/remote/ssh-keys';

/**
 * The Add subscription window with servers (docs/testing/windows/12-remote-agents.md REM-26, REM-27;
 * docs/remote-agents/ui.md, Add subscription): a stored server among the machines with what it has, Claude's form
 * there, and a new server set up inside the window before its subscription. Adding the subscription on the server needs
 * the real server-mode backend (macOS, Linux); on Windows the server's backend is played and refuses it
 * (docs/testing/harness/remote.md).
 */
test.use({ remote: true });

const NAME = 'build box';

test.describe('Remote agents: the Add subscription window', () => {
  test('REM-26 · a stored server is offered with its agents; Claude\'s form there says where the subscription lives',
    cases('REM-26'), async ({ addSubscription: wizard, api, card, server }) => {
      test.setTimeout(240_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      await card.open();

      await test.step('Codex: the server says Codex is missing there; choosing it leads to the install', async () => {
        await card.addSubscriptionFor('codex');
        await wizard.waitOpen();
        await expect.poll(async () => (await wizard.machines()).find((row) => row.id === machine.id)?.detail,
          { timeout: 60_000 }).toMatch(/ · Codex is not installed: the next step installs it$/);
        const row = (await wizard.machines()).find((choice) => choice.id === machine.id);
        expect(row).toMatchObject({ text: NAME, enabled: true });
        await wizard.machine(machine.id).click();
        expect(await wizard.path()).toEqual(['Machine', 'Agent', 'Subscription']);
        await wizard.close.click();
        await wizard.waitClosed();
      });

      await test.step('Claude on the server: its folder form first, then the token form, naming where the subscription is kept', async () => {
        await card.open();
        await card.addSubscriptionFor('claude');
        await wizard.waitOpen();
        await expect.poll(async () => (await wizard.machines()).find((row) => row.id === machine.id)?.detail,
          { timeout: 60_000 }).toMatch(/ · Claude is installed$/);
        await wizard.chooseMachine(machine.id);
        await wizard.waitForStep('Subscription');
        await wizard.folderName.waitFor({ state: 'visible', timeoutMs: 90_000 });
        await wizard.showTokenForm();
        await wizard.tokenNote.waitFor({ state: 'visible', contains: `kept on ${NAME}, in the server's own list` });
      });

      // On Windows the server's backend is played and adds no subscription there (docs/testing/harness/remote.md).
      if (PLAYED_BACKEND) return;
      await test.step('the token added there: the server\'s tile', async () => {
        await wizard.addToken('Team', setupToken());
        await wizard.waitClosed();
        await card.open();
        await card.tile(`${machine.id}/team`).waitFor({ state: 'visible', timeoutMs: 60_000 });
      });
    });

  test('REM-27 · a new server is set up inside the window with the agent, then its subscription follows',
    cases('REM-27'), async ({ addSubscription: wizard, app, sandbox, server }) => {
      test.setTimeout(300_000);
      writeUserKey(sandbox);
      // No agent anywhere yet: the card offers Installations only, the tray menu adds a subscription.
      await app.tray.menu();
      await app.tray.invoke(['Add subscription', 'Codex…']);
      await wizard.waitOpen();
      await wizard.chooseMachine('new');
      const steps = wizard.server;

      await test.step('Add machine\'s steps under the window\'s header; Codex stays ticked', async () => {
        await wizard.waitForStep('Server');
        await steps.fillServer({ address: server.address, login: SETUP_USER, password: SETUP_PASSWORD });
        await steps.readHostKey();
        await wizard.waitForStep('HostKey');
        await steps.trustKey();
        await steps.ensureKey();
        await steps.agent('Codex').waitFor({ match: { isChecked: true, enabled: false } });
        await steps.requiredAgent.waitFor({ text: 'Codex stays ticked: the new subscription needs it.' });
        await steps.name.fill(NAME);
        await steps.checkServer();
        await wizard.waitForStep('Check');
      });

      await test.step('the setup installs Codex; Next goes on to the subscription once the server is connected', async () => {
        await steps.setUp();
        await steps.done.waitFor({ state: 'visible', text: `${NAME} is set up.` });
        expect((await steps.run.steps()).map((step) => step.Key)).toContain('agent:Codex');
        await steps.continue.click();
        await wizard.waitForStep('Subscription');
        if (PLAYED_BACKEND) {
          // The played backend counts every agent installed there as signed in: another subscription's form.
          await wizard.folderName.waitFor({ state: 'visible', timeoutMs: 90_000 });
        } else {
          await wizard.signInIntro.waitFor({
            state: 'visible', contains: `Codex is not signed in on ${NAME} yet`, timeoutMs: 90_000,
          });
          await wizard.signIn.waitFor({ state: 'enabled' });
        }
        expect(await wizard.path())
          .toEqual(['Machine', 'Server', 'HostKey', 'Access', 'Check', 'Install', 'Subscription']);
      });
    });
});
