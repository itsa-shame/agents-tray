import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { secretHolders } from '../../helpers/secrets';
import { SETUP_PASSWORD, SETUP_USER } from '../../services/remote/remote-api';
import type { ScenarioLogin } from '../../services/remote/server-scenario';

/**
 * Add machine's typed refusals (docs/testing/windows/12-remote-agents.md REM-06; docs/remote-agents/ui.md U8): a refused
 * login goes back to Server with its reason worded and ssh's or sudo's own words under it; a server that cannot be set
 * up as it is stays on Check with the refusal. Each made by the fake server's scenario; behind each, what reached it.
 */
test.use({ remote: true });

const WRONG_PASSWORD = 'not the password';

/** The setup login of the default scenario with another way to root. */
function login(access: ScenarioLogin['access']): ScenarioLogin[] {
  return [{ user: SETUP_USER, password: SETUP_PASSWORD, access }];
}

test.describe('Remote agents: Add machine refusals', () => {
  test('REM-06 · a wrong password goes back to Server with the reason; typed again, the check goes on without the key\'s question',
    cases('REM-06'), async ({ machines, addMachine, server, sandbox }) => {
      test.setTimeout(150_000);
      await machines.open();
      await machines.add.click();
      await addMachine.waitOpen();

      await test.step('the login refused: back on Server, the reason, ssh\'s words, the password asked again', async () => {
        await addMachine.throughCheck({ address: server.address, login: SETUP_USER, password: WRONG_PASSWORD });
        await addMachine.waitForStep('Server');
        const [reason, detail] = await addMachine.errorTexts();
        expect(reason).toBe('The login or the password was not accepted. Check them and try again.');
        expect(detail).toContain('Permission denied');
        await addMachine.passwordAgain.waitFor({ state: 'visible', text: 'Enter the password again to retry.' });
        expect((await addMachine.password.query())?.isEmpty).toBe(true);
        expect(server.calls('ssh', 'denied').some((call) => call.user === SETUP_USER)).toBe(true);
        expect(server.calls('ssh', 'step')).toEqual([]);
      });

      await test.step('typed again: the key is trusted already (no question), the check reaches its findings', async () => {
        await addMachine.password.fill(SETUP_PASSWORD);
        await addMachine.readHostKey();
        await addMachine.waitForStep('HostKey');
        await addMachine.keyTrusted.waitFor({ state: 'visible' });
        await addMachine.trust.waitFor({ text: 'Next' });
        await addMachine.trustKey();
        await addMachine.checkServer();
        await addMachine.waitForStep('Check');
        await addMachine.findings.waitFor({ contains: 'sudo with the password' });
        await addMachine.setup.waitFor({ state: 'enabled' });
      });

      expect(secretHolders(sandbox, WRONG_PASSWORD)).toEqual([]);
      expect(secretHolders(sandbox, SETUP_PASSWORD)).toEqual([]);
    });

  test('REM-06 · each refusal is told in its own words: unreachable, no sudo, not allowed to sudo, an unsupported system',
    cases('REM-06', 'REM-05'), async ({ machines, addMachine, server }) => {
      test.setTimeout(240_000);
      await machines.open();
      await machines.add.click();
      await addMachine.waitOpen();
      await addMachine.fillServer({ address: server.address, login: SETUP_USER, password: SETUP_PASSWORD });

      await test.step('an unreachable address: the host key\'s read fails on Server', async () => {
        server.update({ connection: 'unreachable' });
        await addMachine.readHostKey();
        expect(await addMachine.currentStep()).toBe('Server');
        const [reason, detail] = await addMachine.errorTexts();
        expect(reason).toBe('The server does not answer. Check the address, the port, and that the server runs.');
        expect(detail).toContain('Connection timed out');
        expect(server.calls('ssh', 'unreachable').length).toBeGreaterThan(0);
        server.restore();
      });

      /** The check again from Server: the password typed, Next, the trusted key, Check. */
      const probeAgain = async (): Promise<void> => {
        await addMachine.password.fill(SETUP_PASSWORD);
        await addMachine.readHostKey();
        await addMachine.trustKey();
        await addMachine.checkServer();
      };

      await test.step('no sudo on the server: back on Server, "use the root login"', async () => {
        server.update({ logins: login('noSudo') });
        await addMachine.readHostKey();
        await addMachine.trustKey();
        await addMachine.ensureKey();
        await addMachine.checkServer();
        await addMachine.waitForStep('Server');
        expect((await addMachine.errorTexts())[0])
          .toBe('This login is not root and the server has no sudo. Use the root login.');
      });

      await test.step('a login sudo refuses: back on Server, sudo\'s own words under the reason', async () => {
        server.update({ logins: login('notAllowed') });
        await probeAgain();
        await addMachine.waitForStep('Server');
        const [reason, detail] = await addMachine.errorTexts();
        expect(reason).toBe('This login may not use sudo. Use root or a user in the sudo group.');
        expect(detail).toContain('is not in the sudoers file');
      });

      await test.step('an unsupported system: the window stays on Check with the refusal; Set up stays off', async () => {
        server.update({
          logins: login('sudoPassword'),
          os: { id: 'debian', version: '11', name: 'Debian GNU/Linux 11 (bullseye)', machine: 'x86_64', glibc: '2.31',
            systemd: true },
        });
        await probeAgain();
        await addMachine.waitForStep('Check');
        await addMachine.refusal.waitFor({ state: 'visible' });
        const refusal = (await addMachine.refusal.query())?.texts ?? [];
        expect(refusal.slice(0, 2)).toEqual(['This server cannot be set up as it is:',
          'The tray sets up Debian 12 or newer and Ubuntu 22.04 or newer only.']);
        await addMachine.setup.waitFor({ state: 'disabled' });
        expect(server.calls('ssh', 'step').map((call) => call.step)).not.toContain('prepare');
      });
    });
});
