import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { SETUP_PASSWORD, SETUP_USER } from '../../services/remote/remote-api';
import { mappedServer } from '../../services/remote/server-launch';

/**
 * Clean (docs/testing/windows/12-remote-agents.md REM-23; docs/remote-agents/ui.md U10, U21): what goes, the three boxes,
 * a clean that keeps the copies, Add machine finding the part left half-way and setting it up again, then a full clean
 * that leaves the server as it was before the first setup. Behind it: the data kinds the helper was sent.
 */
test.use({ remote: true });

const NAME = 'build box';

test.describe('Remote agents: Clean', () => {
  test('REM-23 · Clean keeping the copies, set up again over the half-way part, then Clean fully: the server as before',
    cases('REM-23', 'REM-10'), async ({ api, addMachine, card, cleanMachine, machines, server, sandbox }) => {
      test.setTimeout(360_000);
      const before = server.state();
      const mapped = await mappedServer(api, server, sandbox, NAME);
      const copyFile = path.join(mapped.copy, 'README.md');
      await card.open();
      await card.serverTile(mapped.machine.id, 'main').waitFor({ state: 'visible', timeoutMs: 30_000 });

      await test.step('the window says what goes; all three boxes ticked; unticking one says what stays', async () => {
        await machines.open();
        await machines.selectRow(mapped.machine.id);
        await machines.clean.click();
        await cleanMachine.waitOpen();
        const form = cleanMachine.form;
        await form.intro.waitFor({ contains: `Cleaning stops the agents' sessions on ${NAME}` });
        expect(await form.ticked()).toEqual({ 'sign-ins': true, transcripts: true, projects: true });
        await form.allNote.waitFor({ state: 'visible' });
        await form.box('projects').toggle(false);
        await form.keepNote.waitFor({ state: 'visible',
          text: 'What is unticked stays in the agents-toolkit account on the server; setting the server up again finds it there.' });
        expect((await form.allNote.query())?.visible ?? false).toBe(false);
        await form.confirm.waitFor({ text: `Clean ${NAME}` });
      });

      await test.step('the clean: its steps, the result above them; the tray forgets the server', async () => {
        const result = await cleanMachine.form.clean();
        expect(result).toBe(`${NAME} is clean. The tray has forgotten it.`);
        expect((await cleanMachine.form.run.steps()).map((step) => [step.Key, step.State]))
          .toEqual([['clean', 'Done'], ['confirm', 'Done']]);
        await cleanMachine.close.click();
        await cleanMachine.waitClosed();
        await machines.row(mapped.machine.id).waitFor({ state: 'detached', timeoutMs: 30_000 });
        await card.open();
        await card.serverTile(mapped.machine.id, 'main').waitFor({ state: 'detached', timeoutMs: 30_000 });
      });

      await test.step('on the server: the helper was sent the two kinds; the copies and the account stay', async () => {
        const cleans = server.calls('ssh', 'helper').filter((call) => call.words === 'clean');
        expect(cleans).toHaveLength(1);
        expect(cleans[0]).toMatchObject({ user: 'agents-toolkit', kinds: ['sign-ins', 'transcripts'] });
        expect(fs.existsSync(copyFile)).toBe(true);
        const state = server.state();
        expect(state.serviceUser).toBe(true);
        expect(state.record).toMatchObject({ state: 'cleaned' });
        expect(state.build ?? null).toBeNull();
      });

      await test.step('Add machine again: the part left half-way, Set up again; it is set up', async () => {
        await machines.open();
        await machines.add.click();
        await addMachine.waitOpen();
        await addMachine.throughCheck({ address: server.address, login: SETUP_USER, password: SETUP_PASSWORD }, NAME);
        await addMachine.waitForStep('Check');
        await addMachine.existing.waitFor({ state: 'visible',
          contains: 'It is this tray\'s, but a setup or a clean stopped half-way. Setting up again finishes it.' });
        await addMachine.setup.waitFor({ state: 'enabled', text: 'Set up again' });
        await addMachine.setUp();
        await addMachine.done.waitFor({ state: 'visible', text: `${NAME} is set up.` });
        await addMachine.close.click();
        await addMachine.waitClosed();
        expect(fs.existsSync(copyFile)).toBe(true);
      });

      await test.step('Clean with every box ticked: the account and the record go; the server is as before the setup', async () => {
        await machines.waitForState(mapped.machine.id, 'connected', 60_000);
        await machines.selectRow(mapped.machine.id);
        await machines.clean.click();
        await cleanMachine.waitOpen();
        expect(await cleanMachine.form.clean()).toBe(`${NAME} is clean. The tray has forgotten it.`);
        const cleans = server.calls('ssh', 'helper').filter((call) => call.words === 'clean');
        expect(cleans.at(-1)).toMatchObject({ kinds: ['sign-ins', 'transcripts', 'projects'] });
        const state = server.state();
        expect({ record: state.record ?? null, serviceUser: state.serviceUser ?? false, linger: state.linger ?? false,
          helper: state.helper ?? false, packages: state.packages ?? [], build: state.build ?? null, agents: state.agents ?? {} })
          .toEqual({ record: before.record ?? null, serviceUser: before.serviceUser ?? false, linger: before.linger ?? false,
            helper: before.helper ?? false, packages: before.packages ?? [], build: before.build ?? null, agents: before.agents ?? {} });
        expect(fs.existsSync(mapped.copy)).toBe(false);
      });
    });
});
