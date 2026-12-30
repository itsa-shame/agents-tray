import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { querySettings } from '../../helpers/db';
import { secretHolders } from '../../helpers/secrets';
import { SETUP_PASSWORD, SETUP_USER } from '../../services/remote/remote-api';
import { writeUserKey } from '../../services/remote/ssh-keys';

/**
 * Add machine, end to end against the sandbox's fake server (docs/testing/windows/12-remote-agents.md REM-02 … REM-07,
 * REM-11): the window's steps as a person goes through them, and behind them what reached the server — host-key reads,
 * logins, the setup's steps and upload, the stored machine and the tray's SSH files.
 */
test.use({ remote: true });

const NAME = 'build box';
const MACHINE = 'build-box';

test.describe('Remote agents: Add machine', () => {
  test('REM-02 · the server step checks address, port, login and key file before any call',
    cases('REM-02'), async ({ machines, addMachine, server }) => {
      await machines.open();
      await machines.add.click();
      await addMachine.waitOpen();

      await test.step('the header lists the five steps, Server current', async () => {
        expect(await addMachine.headerTexts()).toEqual(['1', 'Server', '2', 'Host key', '3', 'Access', '4', 'Check', '5', 'Install']);
        expect(await addMachine.currentStep()).toBe('Server');
      });

      const refusedWith = async (text: string): Promise<void> => {
        await addMachine.next.click();
        await expect.poll(() => addMachine.errorTexts()).toEqual([text]);
        expect(await addMachine.currentStep()).toBe('Server');
      };
      await test.step('each Next stays on Server with what to fix', async () => {
        await refusedWith('Enter a host name or an IP address.');
        await addMachine.address.fill('-oProxyCommand=x');
        await refusedWith('Enter a host name or an IP address.');
        await addMachine.address.fill(server.address);
        await addMachine.port.fill('70000');
        await refusedWith('A port is a number from 1 to 65535.');
        await addMachine.port.fill('22');
        await addMachine.login.fill('');
        await refusedWith('Enter the login name.');
        await addMachine.login.fill(SETUP_USER);
        await addMachine.auth('KeyFile').click();
        await refusedWith('Choose the private key file.');
      });

      await test.step('a key login asks for the sudo password and the key file; a password login for its password', async () => {
        await addMachine.passwordLabel.waitFor({ text: 'sudo password (if sudo asks for one):' });
        await addMachine.keyFile.waitFor({ state: 'visible' });
        await addMachine.browse.waitFor({ state: 'visible' });
        await addMachine.auth('Password').click();
        await addMachine.passwordLabel.waitFor({ text: 'Password:' });
        await addMachine.keyFile.waitFor({ state: 'hidden' });
        // The box shows dots only and never reports what it holds.
        const box = await addMachine.password.query();
        expect(box?.type).toBe('PasswordBox');
        expect(box?.text ?? null).toBeNull();
      });

      expect(server.calls()).toEqual([]);
    });

  test('REM-07 · a server is set up through the window: host key, key and agents, check, the run; it shows connected',
    cases('REM-07', 'REM-03', 'REM-04', 'REM-05', 'REM-11'), async ({ app, machines, addMachine, server, sandbox }) => {
      test.setTimeout(240_000);
      const userKey = writeUserKey(sandbox);
      await machines.open();
      await machines.add.click();
      await addMachine.waitOpen();
      await addMachine.fillServer({ address: server.address, login: SETUP_USER, password: SETUP_PASSWORD });

      await test.step('REM-03: the host key with its type and fingerprint, equal to the server\'s own', async () => {
        await addMachine.readHostKey();
        await addMachine.waitForStep('HostKey');
        const key = server.hostKey();
        await addMachine.keyType.waitFor({ text: key.type });
        await addMachine.fingerprint.waitFor({ text: key.fingerprint });
        await addMachine.trust.waitFor({ text: 'Trust and continue' });
        expect((await addMachine.keyTrusted.query())?.visible ?? false).toBe(false);
        // Reading the key logs nobody in: no step ran, no password went anywhere yet.
        expect(server.calls('ssh', 'step')).toEqual([]);
      });

      await test.step('REM-03: trusted into the tray\'s known hosts, not the person\'s; Back shows it trusted', async () => {
        await addMachine.trustKey();
        const knownHosts = fs.readFileSync(path.join(sandbox.dataDir, 'ssh', 'known_hosts'), 'utf8');
        expect(knownHosts).toContain(server.address);
        expect(fs.existsSync(path.join(sandbox.home, '.ssh', 'known_hosts'))).toBe(false);
        await addMachine.back.click();
        await addMachine.waitForStep('HostKey');
        await addMachine.keyTrusted.waitFor({ state: 'visible', text: 'This key is trusted already.' });
        await addMachine.trust.waitFor({ text: 'Next' });
        await addMachine.trustKey();
      });

      await test.step('REM-04: the name is the address; the person\'s ed25519 key is chosen; New key pair adds one', async () => {
        await addMachine.name.waitFor({ text: server.address });
        const before = await addMachine.key.query();
        expect(before?.selectedValue).toBe(userKey.publicFile);
        expect((before?.options as Array<{ text: string }>).map((option) => option.text))
          .toEqual([`id_ed25519.pub · ssh-ed25519 · ${userKey.fingerprint}`]);
        const original = fs.readFileSync(userKey.publicFile, 'utf8');
        await addMachine.newKey.click();
        await addMachine.waitIdle();
        const made = path.join(sandbox.home, '.ssh', 'id_ed25519_agents_toolkit.pub');
        await addMachine.key.waitFor({ match: { selectedValue: made } });
        expect(fs.existsSync(made)).toBe(true);
        expect(fs.readFileSync(userKey.publicFile, 'utf8')).toBe(original);
        expect((await addMachine.noKeys.query())?.visible ?? false).toBe(false);
      });

      await test.step('REM-04: the agents (Claude ticked: none is installed here), decision 22\'s note; Codex ticked', async () => {
        expect((await addMachine.agent('Claude').query())?.isChecked).toBe(true);
        expect((await addMachine.agent('Codex').query())?.isChecked).toBe(false);
        expect((await addMachine.agent('Antigravity').query())?.isChecked).toBe(false);
        await addMachine.note.waitFor({ contains: 'The server is for your own agents.' });
        await addMachine.agent('Codex').toggle(true);
        await addMachine.name.fill(NAME);
      });

      await test.step('REM-05: the check lists the system, sudo with the password, free space and what it installs', async () => {
        await addMachine.checkServer();
        await addMachine.waitForStep('Check');
        const findings = (await addMachine.findings.query())?.texts ?? [];
        expect(findings.slice(0, 4)).toEqual(['System:', 'Ubuntu 24.04 LTS (x86_64)', 'Administrator rights:', 'sudo with the password']);
        expect(findings).toContain('Free in /home:');
        expect(findings.at(-1)).toMatch(/tmux, git.*server part.*Claude.*Codex/);
        expect((await addMachine.existing.query())?.visible ?? false).toBe(false);
        expect((await addMachine.refusal.query())?.visible ?? false).toBe(false);
        await addMachine.setup.waitFor({ state: 'enabled', text: 'Set up' });
        // The password lived for the probe only: the box is empty again.
        expect((await addMachine.password.query())?.isEmpty).toBe(true);
        const probed = server.calls('ssh', 'step').map((call) => call.step);
        expect(probed).toContain('probe');
        expect(probed).not.toContain('prepare');
      });

      await test.step('REM-07: the run\'s steps, each ending done or "nothing to do"; the result above them', async () => {
        await addMachine.setUp();
        await addMachine.done.waitFor({ state: 'visible', text: `${NAME} is set up.` });
        const steps = await addMachine.run.steps();
        expect(steps.map((step) => step.Key)).toEqual(['prepare', 'packages', 'serviceUser', 'linger', 'helper', 'upload',
          'agent:Claude', 'agent:Codex', 'record', 'verify']);
        expect(steps.map((step) => step.Name)).toEqual(['Prepare', 'Packages', 'Agents\' account and key',
          'Keep running after logout', 'Maintenance helper', 'Server part', 'Install Claude', 'Install Codex',
          'Install record', 'Check the connection']);
        expect(steps.filter((step) => step.State !== 'Done').map((step) => [step.Key, step.State, step.Note]))
          .toEqual([['linger', 'Unavailable', 'not available on this server']]);
        await addMachine.run.outputToggle.click();
        await addMachine.run.output.waitFor({ state: 'visible' });
        await addMachine.run.outputToggle.waitFor({ text: 'Hide output' });
        await addMachine.close.waitFor({ text: 'Close' });
      });

      await test.step('REM-07: on the server: the steps, the upload, the agents, the record of this build', async () => {
        const state = server.state();
        expect(state.record).toMatchObject({ state: 'installed', userCreated: true });
        expect(Object.keys(state.agents ?? {}).sort()).toEqual(['claude', 'codex']);
        const steps = server.calls('ssh', 'step').map((call) => call.step);
        expect(steps).toEqual(expect.arrayContaining(['probe', 'prepare', 'packages', 'serviceUser', 'linger', 'helper',
          'agent', 'record']));
        expect(server.calls('ssh', 'upload')).toHaveLength(1);
        // The setup login signed in with its password through askpass; the agents' account only with the key.
        expect(server.calls('ssh', 'step').filter((call) => call.user === SETUP_USER).map((call) => call.step))
          .toEqual(expect.arrayContaining(['prepare', 'packages', 'serviceUser', 'helper', 'record']));
        for (const call of [...server.calls('ssh', 'step'), ...server.calls('ssh', 'relay'), ...server.calls('ssh', 'upload')]) {
          expect([call.user, call.auth]).toEqual(call.user === SETUP_USER ? [SETUP_USER, 'password'] : ['agents-toolkit', 'publickey']);
        }
        expect(server.calls('ssh', 'relay').length).toBeGreaterThan(0);
      });

      await test.step('REM-07: Close; Settings › Machines shows the server selected, connected, with its address, key, build', async () => {
        await addMachine.close.click();
        await addMachine.waitClosed();
        await machines.row(MACHINE).waitFor({ match: { 'model.IsSelected': true } });
        await machines.waitForState(MACHINE, 'connected');
        const row = (await machines.rows()).find((found) => found.Id === MACHINE);
        expect(row).toMatchObject({ Name: NAME, Address: `agents-toolkit@${server.address}` });
        await machines.address.waitFor({ text: `agents-toolkit@${server.address}` });
        await machines.key.waitFor({ text: path.join(sandbox.home, '.ssh', 'id_ed25519_agents_toolkit') });
        await machines.build.waitFor({ text: server.state().build ?? '' });
        await machines.connection.waitFor({ text: 'connected' });
      });

      await test.step('REM-11: the password is in no log, no database row and no SSH file; the row holds no key', async () => {
        expect(secretHolders(sandbox, SETUP_PASSWORD)).toEqual([]);
        const rows = querySettings<Record<string, unknown>>(sandbox, 'select * from machines');
        expect(rows).toHaveLength(1);
        const stored = JSON.stringify(rows[0]);
        expect(stored).toContain(server.address);
        expect(stored).toContain('agents-toolkit');
        expect(stored).toContain('id_ed25519_agents_toolkit');
        expect(stored).not.toContain('PRIVATE KEY');
        expect(stored).not.toContain(SETUP_PASSWORD);
      });
      void app;
    });
});
