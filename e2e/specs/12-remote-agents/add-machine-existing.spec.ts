import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { SETUP_PASSWORD, SETUP_USER } from '../../services/remote/remote-api';

/**
 * Add machine against a server that is not fresh, and a run stopped half-way (docs/testing/windows/12-remote-agents.md
 * REM-08 … REM-10; docs/remote-agents/ui.md U7, U9): Cancel and Retry; decision 20's box for this tray's older server
 * part (Update in place) and another install's (Clean first, then Set up through the same session).
 */
test.use({ remote: true });

const NAME = 'build box';
const FIELDS = { login: SETUP_USER, password: SETUP_PASSWORD };
/** Another tray install's id in an install record (made up: 32 hex digits, as install ids are). */
const FOREIGN_OWNER = '0123456789abcdef0123456789abcdef';

test.describe('Remote agents: Add machine on a server that is not fresh', () => {
  test('REM-08 · Cancel stops the setup; Retry asks for the password again and the second setup ends set up',
    cases('REM-08'), async ({ machines, addMachine, server }) => {
      test.setTimeout(240_000);
      await machines.open();
      await machines.add.click();
      await addMachine.waitOpen();
      await addMachine.throughCheck({ address: server.address, ...FIELDS }, NAME);

      await test.step('Cancel while Packages runs: Stopping…, then cancelled with what it means; Retry shows', async () => {
        server.update({ steps: { packages: { delayMs: 30_000 } } });
        await addMachine.setup.click();
        await addMachine.waitForStep('Install');
        await addMachine.run.waitForStep('packages', 'Running', 60_000);
        await addMachine.cancelRun.click();
        const failure = await addMachine.run.failureTexts(60_000);
        expect(failure.join('\n')).toContain(
          'Cancelled. A step already started on the server runs to its end; the next run picks it up.');
        await addMachine.retry.waitFor({ state: 'visible' });
        expect(server.state().record?.state ?? 'none').not.toBe('installed');
      });

      await test.step('Retry: back on Server, the password asked again; the second setup ends set up', async () => {
        server.update({ steps: {} });
        await addMachine.retry.click();
        await addMachine.waitForStep('Server');
        await addMachine.passwordAgain.waitFor({ state: 'visible', text: 'Enter the password again to retry.' });
        await addMachine.password.fill(SETUP_PASSWORD);
        await addMachine.readHostKey();
        await addMachine.trustKey();
        await addMachine.checkServer();
        await addMachine.waitForStep('Check');
        await addMachine.setUp();
        await addMachine.done.waitFor({ state: 'visible', text: `${NAME} is set up.` });
        expect(server.state().record).toMatchObject({ state: 'installed' });
      });
    });

  test('REM-09 · this tray\'s older server part: the box says so, Update in place keeps the server\'s data',
    cases('REM-09'), async ({ machines, addMachine, server }) => {
      test.setTimeout(180_000);
      server.update({
        existing: { owner: 'self', build: '0.9.0+old', state: 'installed', userCreated: true, packagesAdded: ['tmux', 'git'] },
        missingPackages: [],
      });
      // A sign-in the server's subscriptions keep there.
      const signIn = path.join(server.home, '.claude', '.credentials.json');
      fs.mkdirSync(path.dirname(signIn), { recursive: true });
      fs.writeFileSync(signIn, '{"made-up": true}\n');
      await machines.open();
      await machines.add.click();
      await addMachine.waitOpen();
      await addMachine.throughCheck({ address: server.address, ...FIELDS }, NAME);
      await addMachine.waitForStep('Check');

      await test.step('the box names the older build; the button reads Update in place, Clean first beside it', async () => {
        await addMachine.existing.waitFor({ state: 'visible' });
        expect((await addMachine.existing.query())?.texts).toEqual(['A server part is there already',
          'It is this tray\'s, of an older build (0.9.0+old). Update it in place: subscriptions, sign-ins and copies stay.']);
        await addMachine.setup.waitFor({ state: 'enabled', text: 'Update in place' });
        await addMachine.cleanFirst.waitFor({ state: 'visible' });
        expect((await addMachine.refusal.query())?.visible ?? false).toBe(false);
      });

      await test.step('Update in place ends set up; this build is there, the sign-in stays', async () => {
        await addMachine.setUp();
        await addMachine.done.waitFor({ state: 'visible', text: `${NAME} is set up.` });
        const state = server.state();
        expect(state.record?.build).not.toBe('0.9.0+old');
        expect(state.record).toMatchObject({ state: 'installed', build: state.build });
        expect(fs.readFileSync(signIn, 'utf8')).toBe('{"made-up": true}\n');
        expect(server.calls('ssh', 'step').map((call) => call.step)).not.toContain('clean');
      });
    });

  test('REM-10 · another install\'s server part: Set up is off; Clean first cleans through the session, then Set up',
    cases('REM-10'), async ({ machines, addMachine, server }) => {
      test.setTimeout(240_000);
      server.update({ existing: { owner: FOREIGN_OWNER, build: '0.9.0+other', state: 'installed', userCreated: true } });
      await machines.open();
      await machines.add.click();
      await addMachine.waitOpen();
      await addMachine.throughCheck({ address: server.address, ...FIELDS }, NAME);
      await addMachine.waitForStep('Check');

      await test.step('the refusal and the box name the other install; Set up is off, Clean first offered', async () => {
        await addMachine.refusal.waitFor({ state: 'visible' });
        expect((await addMachine.refusal.query())?.texts?.slice(0, 2)).toEqual(['This server cannot be set up as it is:',
          'The server part belongs to another tray install. Clean it first.']);
        await addMachine.existing.waitFor({ contains: 'It belongs to another tray install.' });
        await addMachine.setup.waitFor({ state: 'disabled' });
        await addMachine.cleanFirst.waitFor({ state: 'visible' });
      });

      await test.step('Clean first: the three boxes ticked; the clean runs through the setup login, then Set up is on', async () => {
        await addMachine.cleanFirst.click();
        await addMachine.clean.confirm.waitFor({ state: 'visible', text: `Clean ${NAME}` });
        expect(await addMachine.clean.ticked()).toEqual({ 'sign-ins': true, transcripts: true, projects: true });
        await addMachine.clean.allNote.waitFor({ state: 'visible' });
        const result = await addMachine.clean.clean();
        expect(result).toBe('The server is clean. Continue with the setup.');
        const cleaned = server.calls('ssh', 'step').filter((call) => call.step === 'clean');
        expect(cleaned).toHaveLength(1);
        expect(cleaned[0]).toMatchObject({ user: SETUP_USER, kinds: ['sign-ins', 'transcripts', 'projects'] });
        await addMachine.setup.waitFor({ state: 'enabled', text: 'Set up' });
      });

      await test.step('the setup through the same session ends set up, the part now this install\'s', async () => {
        await addMachine.setUp();
        await addMachine.done.waitFor({ state: 'visible', text: `${NAME} is set up.` });
        expect(server.state().record).toMatchObject({ state: 'installed' });
        expect(server.state().record?.owner).not.toBe(FOREIGN_OWNER);
        // No probe of its own: the check's and the clean's confirming look only; the setup went on through the session.
        expect(server.calls('ssh', 'step').filter((call) => call.step === 'probe' && call.user === SETUP_USER))
          .toHaveLength(2);
      });
    });
});
