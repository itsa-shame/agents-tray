import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { querySettings } from '../../helpers/db';
import { CLIENT } from '../../services/clients';
import { addMachine, type FolderInfo, mapFolder, waitForFolder } from '../../services/remote/remote-api';
import { workFolder } from '../../services/sandbox/sandbox';

/**
 * Settings › Machines (docs/testing/windows/12-remote-agents.md REM-01, REM-20 … REM-22, REM-24): the table with this
 * computer, a server's connection as it goes and comes back, an update offered for another build, rename and remove.
 * The server is added through the backend's API where the window is not what the case is about.
 */
test.use({ remote: true });

const NAME = 'build box';

test.describe('Remote agents: Settings › Machines', () => {
  test('REM-01 · the page with this computer only: after Agents, one row, + only; search finds it; no machine selects',
    cases('REM-01'), async ({ machines, settings, subscriptions, installations }) => {
      await machines.open();

      await test.step('Machines is a top-level page right after the Agents section, whose last page it follows', async () => {
        const rows = await settings.treeRows();
        const at = rows.findIndex((row) => row.page === 'Machines');
        expect(rows[at]).toMatchObject({ depth: 0, selected: true });
        expect(rows[at - 1].page).toBe(CLIENT.settingsPages[CLIENT.settingsPages.indexOf('Machines') - 1]);
        // Where the client has them, the folders' pages are listed under Machines; the next section is Launch.
        const under = rows.slice(at + 1, rows.findIndex((row, index) => index > at && row.depth === 0));
        expect([[], ['FolderSync', 'Mutagen']]).toContainEqual(under.map((row) => row.page));
        expect(rows[at + 1 + under.length].page).toBe('Launch');
      });

      await test.step('one row, this computer, selected, no address, state —; + on, − and ✎ off', async () => {
        const rows = await machines.rows();
        expect(rows).toHaveLength(1);
        expect(rows[0]).toMatchObject({ id: 'machine:local', Address: '', State: '—', IsSelected: true });
        expect(rows[0].Name).toMatch(/^This computer \(.+\)$/);
        await machines.add.waitFor({ state: 'enabled' });
        await machines.remove.waitFor({ state: 'disabled' });
        await machines.rename.waitFor({ state: 'disabled' });
        expect((await machines.details.query())?.visible ?? false).toBe(false);
      });

      await test.step('searching for ssh, or for сервер, keeps the Machines page', async () => {
        for (const word of ['ssh', 'сервер']) {
          await settings.search.fill(word);
          await expect.poll(async () => (await settings.treeRows()).map((row) => row.page)).toContain('Machines');
        }
        await settings.search.fill('');
      });

      await test.step('Subscriptions and Installations show no Machine select', async () => {
        await settings.goTo('Subscriptions');
        await subscriptions.agent.waitFor({ state: 'visible' });
        expect((await subscriptions.machine.query())?.visible ?? false).toBe(false);
        await settings.goTo('Versions');
        await installations.agent.waitFor({ state: 'visible' });
        expect((await installations.machine.query())?.visible ?? false).toBe(false);
      });
    });

  test.describe('with Claude here', () => {
    test.use({ agents: ['claude'] });

    test('REM-20 · an unreachable server: its state and problem, faint tiles, New agent waiting with the reason; back by itself',
      cases('REM-20'), async ({ api, card, machines, server }) => {
        test.setTimeout(300_000);
        const machine = await addMachine(api, server, ['claude'], NAME);
        const tile = card.serverTile(machine.id, 'main');
        await card.open();
        await tile.waitFor({ state: 'visible', timeoutMs: 30_000 });
        await tile.waitFor({ match: { 'model.Opacity': 1 } });

        await test.step('cut: the state turns unreachable in red, the problem with what to do and the next try', async () => {
          server.cut();
          await machines.open();
          await machines.selectRow(machine.id);
          await machines.waitForState(machine.id, 'unreachable', 120_000);
          expect((await machines.rows()).find((row) => row.Id === machine.id)?.Level).toBe('Critical');
          await machines.problem.waitFor({ state: 'visible', contains: 'The server does not answer.' });
          expect((await machines.problem.query())?.text).toMatch(/tries again at \d{1,2}:\d{2}:\d{2}/);
          await machines.openFolders(machine.id);
          await machines.addFolder.waitFor({ state: 'disabled' });
        });

        await test.step('the card: the server\'s tile faint; selected, New agent waits and says why', async () => {
          await card.open();
          await tile.waitFor({ match: { 'model.Opacity': 0.45 }, timeoutMs: 30_000 });
          await tile.click();
          const reason = `${NAME} is not connected: unreachable`;
          await card.serverDetails(machine.id, 'main').byId('details-unavailable').waitFor({ state: 'visible', text: reason });
          await card.launchNote.waitFor({ state: 'visible', text: reason });
          const newAgent = await card.newAgent.waitFor({ state: 'disabled' });
          expect(newAgent?.tooltip).toBe(reason);
        });

        await test.step('this computer\'s tile works as before', async () => {
          await card.tile('main').click();
          await card.newAgent.waitFor({ state: 'enabled' });
          expect((await card.launchNote.query())?.visible ?? false).toBe(false);
        });

        await test.step('restored: connected again, the tile drawn in full', async () => {
          server.restore();
          await tile.waitFor({ match: { 'model.Opacity': 1 }, timeoutMs: 120_000 });
          await machines.open();
          await machines.waitForState(machine.id, 'connected', 30_000);
        });
      });
  });

  test('REM-21 · a server part of another build: needs update, both builds named, Update runs four steps and connects',
    cases('REM-21'), async ({ api, machines, server }) => {
      test.setTimeout(300_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      const thisBuild = server.state().build!;

      await test.step('an older tray\'s part there: the link finds it on its next connection', async () => {
        server.installedBuild('0.9.0+old');
        server.cut();
        await machines.open();
        await machines.selectRow(machine.id);
        await machines.waitForState(machine.id, 'unreachable', 120_000);
        server.restore();
        await machines.waitForState(machine.id, 'needs update', 120_000);
      });

      await test.step('the text names both builds; Update is the accent button', async () => {
        await machines.updateHelp.waitFor({ state: 'visible',
          text: `The server part there is build 0.9.0+old; this tray is ${thisBuild}. Update puts this tray's build there.` });
        const update = await machines.update.waitFor({ state: 'enabled' });
        expect(update?.kind).toBe('Accent');
      });

      await test.step('Update: look, upload, record, check in its sheet; updated, then connected', async () => {
        await machines.runUpdate();
        await machines.updateDone.waitFor({ state: 'visible', text: `${NAME} is updated.`, timeoutMs: 120_000 });
        const steps = await machines.updateRun.steps();
        expect(steps.map((step) => [step.Key, step.State])).toEqual([['probe', 'Done'], ['upload', 'Done'],
          ['record', 'Done'], ['verify', 'Done']]);
        await machines.waitForState(machine.id, 'connected', 120_000);
        expect(server.state().build).toBe(thisBuild);
        expect(server.calls('ssh', 'upload')).toHaveLength(2);
        expect(server.calls('ssh', 'helper').map((call) => call.words)).toContain('update');
        await machines.settings.sheet.dismiss('update');
        const update = await machines.update.query();
        expect(update?.kind).toBe('Standard');
      });
    });

  test('REM-22 · rename in place: the row and the tiles read the new name, the id and address stay; an empty name is refused',
    cases('REM-22'), async ({ api, card, machines, server, sandbox }) => {
      test.setTimeout(180_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      await machines.open();
      await machines.selectRow(machine.id);

      await test.step('a double click on the name, builder, Enter', async () => {
        await machines.renameTo(machine.id, 'builder');
        await machines.row(machine.id).waitFor({ match: { 'model.Name': 'builder', 'model.IsEditing': false } });
        expect((await machines.rows()).find((row) => row.Id === machine.id)?.Address).toBe(`agents-toolkit@${server.address}`);
        await expect.poll(() => querySettings<{ name: string }>(sandbox, 'select name from machines').map((row) => row.name))
          .toEqual(['builder']);
        expect(fs.readFileSync(path.join(sandbox.dataDir, 'ssh', 'config'), 'utf8')).toContain(`agents-tray-${machine.id}`);
      });

      await test.step('the card\'s tile names builder', async () => {
        await card.open();
        const tile = card.serverTile(machine.id, 'main');
        await tile.waitFor({ state: 'visible', timeoutMs: 30_000 });
        await expect.poll(async () => (await tile.query())?.tooltip ?? '').toContain('Runs on builder');
      });

      await test.step('✎ and an empty name: refused with the rule, the old name kept', async () => {
        await machines.open();
        await machines.selectRow(machine.id);
        await machines.rename.click();
        await machines.nameEditor.fill('', { submit: true });
        await machines.nameError.waitFor({ state: 'visible', text: 'A name is 1 to 40 characters on one line.' });
        expect(querySettings<{ name: string }>(sandbox, 'select name from machines').map((row) => row.name)).toEqual(['builder']);
      });
    });

  test('REM-24 · Remove asks first and says what stays; the machine, its tiles and folders leave the tray, the server keeps all',
    cases('REM-24'), async ({ api, app, card, machines, server, sandbox }) => {
      test.setTimeout(180_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      const folder = workFolder(sandbox, 'site');
      fs.writeFileSync(path.join(folder, 'README.md'), '# site\n');
      await mapFolder(api, machine.id, folder);
      const mapped = await waitForFolder(api, folder, (state: FolderInfo) => state.activity === 'inStep');
      const copy = server.onDisk(mapped.serverFolder);
      await card.open();
      await card.serverTile(machine.id, 'main').waitFor({ state: 'visible', timeoutMs: 30_000 });

      await test.step('the question names the server and points to Clean…', async () => {
        await machines.open();
        await machines.selectRow(machine.id);
        await machines.remove.click();
        const dialog = await app.dialogs.waitFor();
        expect(dialog.title).toBe(`Remove ${NAME}?`);
        expect(dialog.message).toContain('Nothing on the server changes');
        expect(dialog.message).toContain('use Clean… instead');
        expect(dialog.buttons).toEqual(['Remove', 'Cancel']);
        await app.dialogs.answer('Remove');
      });

      await test.step('the tray forgets it: row, tile, folder mapping, SSH entry', async () => {
        await machines.row(machine.id).waitFor({ state: 'detached' });
        expect((await machines.rows()).map((row) => row.id)).toEqual(['machine:local']);
        await expect.poll(async () => (await api.call<FolderInfo[]>('folders.list')).length).toBe(0);
        await expect.poll(() => fs.readFileSync(path.join(sandbox.dataDir, 'ssh', 'config'), 'utf8'))
          .not.toContain(`agents-tray-${machine.id}`);
        await card.open();
        await card.serverTile(machine.id, 'main').waitFor({ state: 'detached', timeoutMs: 30_000 });
      });

      await test.step('the server keeps its account, its part and the copy', async () => {
        const state = server.state();
        expect(state.serviceUser).toBe(true);
        expect(state.record).toMatchObject({ state: 'installed' });
        expect(fs.existsSync(path.join(copy, 'README.md'))).toBe(true);
        expect(server.calls('ssh', 'helper').map((call) => call.words)).not.toContain('clean');
      });
    });
});
