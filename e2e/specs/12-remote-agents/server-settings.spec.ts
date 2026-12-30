import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { selectOptions } from '../../pages/settings/settings-window';
import { PLAYED_BACKEND } from '../../services/remote/fake-server';
import { addMachine, waitForConnection } from '../../services/remote/remote-api';

/**
 * A server's subscriptions and agents' CLIs on the existing pages with the Machine select (docs/testing/windows/
 * 12-remote-agents.md REM-12, REM-13; docs/remote-agents/ui.md U2, U3). What the page shows of the machine is the
 * client's and runs everywhere; what the server's own backend answers — a sign-in's command, its installs, a freeze
 * written there — needs the real server-mode backend behind the relay (macOS, Linux): on Windows it is played and
 * refuses those calls as unsupported (docs/testing/harness/remote.md), so those tests are skipped there.
 */
test.use({ remote: true });

const NAME = 'build box';
const REAL_ONLY = 'the server\'s own backend is played on Windows: it answers no sign-in command, installs or freeze '
  + '(docs/testing/harness/remote.md); runs on macOS and Linux, where the real server-mode backend serves the fake server';

test.describe('Remote agents: a server\'s subscriptions and CLIs', () => {
  test('REM-12 · Subscriptions on a server: the Machine select names it, its agents, its note while unreachable',
    cases('REM-12'), async ({ api, machines, server, subscriptions }) => {
      test.setTimeout(240_000);
      const machine = await addMachine(api, server, ['claude', 'codex'], NAME);
      await machines.open();
      await machines.selectRow(machine.id);

      await test.step('the link opens Subscriptions with the server chosen; the agents installed there', async () => {
        await machines.subscriptionsLink.waitFor({ text: `Subscriptions on ${NAME}` });
        await machines.subscriptionsLink.click();
        const select = await subscriptions.machine.waitFor({ state: 'visible', match: { selectedValue: machine.id } });
        expect(selectOptions(select).map((option) => option.value)).toEqual(['local', machine.id]);
        expect(selectOptions(select)[1].text).toBe(NAME);
        expect(selectOptions(select)[0].text).toMatch(/^This computer \(.+\)$/);
        await expect.poll(async () => selectOptions(await subscriptions.agent.query()).map((option) => option.value))
          .toEqual(['Claude', 'Codex']);
        await subscriptions.agent.select('Claude');
        // A server's rows are keyed by subscription key: <machine>/<id>.
        await expect.poll(async () => (await subscriptions.rows()).map((row) => row.id))
          .toContain(`subscription:${machine.id}/main`);
        expect((await subscriptions.machineNote.query())?.visible ?? false).toBe(false);
      });

      await test.step('unreachable: its last data with the reason in the caution note', async () => {
        server.cut();
        await waitForConnection(api, machine.id, 'unreachable', 120_000);
        await subscriptions.machineNote.waitFor({ state: 'visible', contains: `${NAME} is not connected: unreachable` });
        server.restore();
        await waitForConnection(api, machine.id, 'connected', 120_000);
        await subscriptions.machineNote.waitFor({ state: 'hidden', timeoutMs: 30_000 });
      });

      await test.step('This computer again: the page shows this computer\'s data, no note', async () => {
        await subscriptions.machine.select('local');
        await subscriptions.machine.waitFor({ match: { selectedValue: 'local' } });
        expect((await subscriptions.machineNote.query())?.visible ?? false).toBe(false);
      });
    });

  test('REM-12 · a sign-in on the server runs the agent\'s own sign-in there through ssh -t in a terminal here',
    cases('REM-12'), async ({ api, hub, machines, server, subscriptions }) => {
      test.skip(PLAYED_BACKEND, REAL_ONLY);
      test.setTimeout(240_000);
      const machine = await addMachine(api, server, ['claude', 'codex'], NAME);
      await machines.open();
      await machines.selectRow(machine.id);
      await machines.subscriptionsLink.click();
      await subscriptions.machine.waitFor({ match: { selectedValue: machine.id } });
      // The agent select lists the server's agents once a scan has brought the server's part, which can follow the
      // connection by a moment.
      await expect.poll(async () => selectOptions(await subscriptions.agent.query()).map((option) => option.value))
        .toEqual(['Claude', 'Codex']);
      await subscriptions.chooseAgent('Codex');
      const terminals = hub.terminalRequests().length;
      await subscriptions.add.click();
      // The Add subscription window, on the page's server: Next, then the main subscription's sign-in there.
      const wizard = subscriptions.folderForm.wizard;
      await wizard.waitOpen();
      await wizard.next.click();
      await wizard.signIn.click();
      await expect.poll(() => hub.terminalRequests().length, { timeout: 30_000 }).toBeGreaterThan(terminals);
      const terminal = hub.terminalRequests().at(-1)!;
      expect([terminal.program, ...terminal.arguments].join(' ')).toMatch(/ssh.* -t /);
      await expect.poll(() => server.calls('ssh', 'terminal').length, { timeout: 30_000 }).toBeGreaterThan(0);
      const played = server.calls('ssh', 'terminal').at(-1)!;
      expect(String(played.command)).toMatch(/agents-toolkit-cli$/);
      expect(played.arguments).toEqual(expect.arrayContaining(['run', '--agent', 'codex', '--sign-in', '--device-auth']));
    });

  test('REM-13 · Installations on a server: the Machine select and the table\'s label name it',
    cases('REM-13'), async ({ api, installations, machines, server }) => {
      test.setTimeout(180_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      await machines.open();
      await machines.selectRow(machine.id);
      await machines.installsLink.waitFor({ text: `Agents' CLIs on ${NAME}` });
      await machines.installsLink.click();
      await installations.machine.waitFor({ state: 'visible', match: { selectedValue: machine.id } });
      await installations.installsField.waitFor({ text: `Found on ${NAME}:` });
      await installations.machine.select('local');
      await installations.installsField.waitFor({ text: 'Found on this computer:' });
    });

  test('REM-13 · the server\'s installs are listed with their versions; Freeze updates is written there',
    cases('REM-13'), async ({ api, installations, machines, server }) => {
      test.skip(PLAYED_BACKEND, REAL_ONLY);
      test.setTimeout(240_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      await machines.open();
      await machines.selectRow(machine.id);
      await machines.installsLink.click();
      await installations.machine.waitFor({ match: { selectedValue: machine.id } });
      await installations.chooseAgent('Claude');
      const row = await installations.waitForRow({ Version: '2.1.2' }, 60_000);
      expect(row.Executable).toBe(server.serverPath('.local/bin/claude'));
      await installations.freeze.waitFor({ state: 'enabled', timeoutMs: 30_000 });
      await installations.setFrozen(true);
      await installations.settings.waitClosed();
      await machines.open();
      await machines.selectRow(machine.id);
      await machines.installsLink.click();
      await installations.machine.waitFor({ match: { selectedValue: machine.id } });
      await installations.chooseAgent('Claude');
      await installations.freeze.waitFor({ match: { isChecked: true }, timeoutMs: 30_000 });
    });
});
