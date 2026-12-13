import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { PLAYED_BACKEND } from '../../services/remote/fake-server';
import { git, makeRepository, readIfThere } from '../../services/remote/git-repo';
import { addMachine, type FolderInfo, waitForFolder } from '../../services/remote/remote-api';
import { launchOnServer, mappedServer } from '../../services/remote/server-launch';
import { workFolder } from '../../services/sandbox/sandbox';

/**
 * A server on the card (docs/testing/windows/12-remote-agents.md REM-14 … REM-17; docs/remote-agents/ui.md U14, U15,
 * U17, U19, U20): its tiles, New agent in a folder without a copy (the review, the first copy's progress, the agent in
 * the server's tmux, its row), detached / Attach / Stop, Open folder, Recent and Resume through the mapping.
 */
test.use({ remote: true });

const NAME = 'build box';
const ROW_TIMEOUT_MS = 30_000;

test.describe('Remote agents: the card', () => {
  test.describe('with Claude here', () => {
    test.use({ agents: ['claude'] });

    test('REM-14 · a server\'s tile comes after this computer\'s with the server mark; tooltip, plan and launch line name it',
      cases('REM-14'), async ({ api, card, server }) => {
        test.setTimeout(150_000);
        // The server's subscription's usage as its backend reports it.
        if (PLAYED_BACKEND) server.update({ usage: { main: { fiveHour: 42, weekly: 17, plan: 'max' } } });
        const machine = await addMachine(api, server, ['claude'], NAME);
        await card.open();
        const tile = card.serverTile(machine.id, 'main');
        await tile.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });

        await test.step('this computer\'s tile first, then the server\'s; only the server\'s has the mark', async () => {
          const ids = (await card.window.byId('tile:*').queryAll()).filter((found) => found.visible)
            .sort((a, b) => (a.bounds?.y ?? 0) - (b.bounds?.y ?? 0) || (a.bounds?.x ?? 0) - (b.bounds?.x ?? 0))
            .map((found) => found.id);
          expect(ids).toEqual(['tile:main', `tile:${machine.id}/main`]);
          await tile.byId('tile-machine').waitFor({ state: 'visible' });
          expect((await card.tile('main').byId('tile-machine').query())?.visible ?? false).toBe(false);
        });

        await test.step('the tooltip says where it runs; the plan line and the launch line end with the server', async () => {
          const shown = await tile.query();
          expect(shown?.tooltip).toContain(`Runs on ${NAME}`);
          await tile.click();
          await card.launchName.waitFor({ text: `Claude · Main · ${NAME}` });
          await expect.poll(async () => (await tile.query())?.model?.['Row.Plan']).toMatch(new RegExp(`(^| · )${NAME}$`));
          await card.newAgent.waitFor({ state: 'enabled' });
        });

        if (PLAYED_BACKEND) {
          await test.step('its limits come from the server\'s scan', async () => {
            await expect.poll(async () => (await tile.query())?.model?.RingsText, { timeout: 30_000 }).toBe('42% · 17%');
          });
        }
      });
  });

  test('REM-15 · New agent on a server in a new folder: the review, the first copy on the tile, the agent there, its row',
    cases('REM-15', 'REM-19'), async ({ api, card, folderReview, hub, server, sandbox }) => {
      test.setTimeout(300_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      const repo = workFolder(sandbox, 'remote-repo');
      makeRepository(repo, { '.gitignore': 'bin/\n.env\n', 'README.md': '# remote repo\n', 'src/main.txt': 'one\ntwo\n' },
        { crlf: true });
      fs.mkdirSync(path.join(repo, 'bin'));
      fs.writeFileSync(path.join(repo, 'bin', 'app.dll'), 'made-up build output\n');
      fs.writeFileSync(path.join(repo, '.env'), 'TOKEN=made-up\n');
      fs.writeFileSync(path.join(repo, 'scratch.tmp'), 'stays here\n');
      await card.open();
      await card.serverTile(machine.id, 'main').click();

      await test.step('the review: git\'s rules, what git ignores now, no own patterns, the CRLF question with LF chosen', async () => {
        await card.newAgentIn(repo);
        expect(await folderReview.waitOpen()).toBe(`Copy folder to ${NAME}`);
        await folderReview.intro.waitFor({ text: `${repo} is not on ${NAME} yet. Before the first copy, check what stays on this computer.` });
        const rules = await folderReview.lines(folderReview.gitRules);
        expect(rules.some((rule) => rule.includes('bin'))).toBe(true);
        expect(rules.some((rule) => rule.includes('.env'))).toBe(true);
        expect((await folderReview.lines(folderReview.ignoredNow)).sort()).toEqual(['.env', 'bin/']);
        expect((await folderReview.patterns.query())?.text ?? '').toBe('');
        await folderReview.crlf.waitFor({ state: 'visible' });
        expect((await folderReview.crlf.query())?.texts?.join('\n')).toMatch(/\d+ files here have CRLF line endings/);
        expect((await folderReview.lf.query())?.isChecked).toBe(true);
        expect((await folderReview.keepCrlf.query())?.isChecked).toBe(false);
        expect((await folderReview.uncommitted.query())?.visible ?? false).toBe(false);
        await folderReview.confirm.waitFor({ text: 'Copy and start' });
      });

      await test.step('Copy and start, the first pass held: the tile\'s bar and the launch line follow the copy', async () => {
        server.update({ holdSync: true });
        await folderReview.confirmWith(['*.tmp']);
        await folderReview.waitClosed();
        const tile = card.serverTile(machine.id, 'main');
        await tile.byId('tile-progress').waitFor({ state: 'visible', timeoutMs: 30_000 });
        const note = await card.launchNote.waitFor({ state: 'visible', timeoutMs: 30_000 });
        expect(note?.text).toMatch(new RegExp(`^(Copying to ${NAME}: |Preparing the copy on ${NAME}…)`));
        server.update({ holdSync: false });
        await tile.byId('tile-progress').waitFor({ state: 'hidden', timeoutMs: 90_000 });
      });

      const agent = await test.step('the agent runs on the server in the copy; its row has the mark and the server first', async () => {
        const started = await hub.waitForAgent('claude', 90_000);
        const row = card.session(started.info.sessionId!);
        await row.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
        await row.byId('session-machine').waitFor({ state: 'visible' });
        expect(String((await row.query())?.model?.['Row.Details'])).toMatch(new RegExp(`^${NAME} · `));
        expect(server.calls('ssh', 'attach').filter((call) => call.new === true)).toHaveLength(1);
        return started;
      });

      await test.step('the copy has the files but bin/, .env and *.tmp; git is clean there; the repository is on LF', async () => {
        const mapping = await waitForFolder(api, repo, (state: FolderInfo) => state.activity === 'inStep');
        const copy = server.onDisk(mapping.serverFolder);
        expect(path.resolve(agent.info.cwd ?? '')).toBe(path.resolve(copy));
        expect(readIfThere(path.join(copy, 'README.md'))).toBe('# remote repo\n');
        for (const left of ['bin', '.env', 'scratch.tmp']) expect(fs.existsSync(path.join(copy, left)), left).toBe(false);
        expect(git(copy, 'status', '--porcelain')).toBe('');
        expect(git(repo, 'config', 'core.autocrlf')).toBe('false');
        expect(fs.readFileSync(path.join(repo, 'README.md'), 'utf8')).not.toContain('\r');
        expect(server.calls('mutagen', 'create')).toHaveLength(1);
      });
    });

  test('REM-16 · a server\'s session detached when its terminal goes; Attach shows the ring until one is back; Stop ends it there',
    cases('REM-16'), async ({ api, app, card, hub, server, sandbox }) => {
      test.setTimeout(300_000);
      const mapped = await mappedServer(api, server, sandbox, NAME);
      const { agent, launch } = await launchOnServer(api, hub, mapped);
      await card.open();
      const row = card.session(agent.info.sessionId!);
      await row.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });

      await test.step('the terminal closed: the cord mark, "detached" last in the details, Attach instead of Go to window', async () => {
        server.detach(launch);
        await row.waitFor({ match: { 'model.Row.Detached': true }, timeoutMs: ROW_TIMEOUT_MS });
        await row.byId('session-detached').waitFor({ state: 'visible' });
        expect(String((await row.query())?.model?.['Row.Details'])).toMatch(/ · detached$/);
        await row.hover();
        await row.byId('attach').waitFor({ state: 'visible' });
        expect((await row.byId('focus').query())?.visible ?? false).toBe(false);
        expect(server.sessions().map((session) => session.name)).toContain(launch);
      });

      await test.step('Attach: the ring until a terminal shows the session, then the mark goes', async () => {
        const terminals = hub.terminalRequests().length;
        await row.byId('attach').click();
        await row.byId('session-attaching').waitFor({ state: 'visible' });
        await expect.poll(() => hub.terminalRequests().length, { timeout: 30_000 }).toBeGreaterThan(terminals);
        await expect.poll(() => server.clients(launch).length, { timeout: 30_000 }).toBeGreaterThan(0);
        await row.waitFor({ match: { 'model.Row.Detached': false, 'model.Row.Attaching': false }, timeoutMs: ROW_TIMEOUT_MS });
        expect((await row.byId('session-detached').query())?.visible ?? false).toBe(false);
      });

      await test.step('Stop asks first, then ends the agent on the server; the row goes', async () => {
        await row.hover();
        await row.byId('focus').waitFor({ state: 'visible' });
        await row.byId('stop').click();
        const dialog = await app.dialogs.waitFor();
        expect(dialog.title).toBe('Stop session?');
        await app.dialogs.answer('Stop');
        await expect.poll(() => server.sessions().length, { timeout: 30_000 }).toBe(0);
        await row.waitFor({ state: 'detached', timeoutMs: ROW_TIMEOUT_MS });
        if (PLAYED_BACKEND) expect(server.calls('backend', 'machine.sessions.stop').length).toBeGreaterThan(0);
      });
    });

  test('REM-17 · Open folder is the local folder; Recent names the server and the folder; Resume goes through the mapping',
    cases('REM-17'), async ({ api, app, card, hub, server, sandbox }) => {
      test.setTimeout(300_000);
      const mapped = await mappedServer(api, server, sandbox, NAME, 'remote-repo');
      const { agent } = await launchOnServer(api, hub, mapped);
      const sessionId = agent.info.sessionId!;
      await card.open();

      await test.step('Open folder of a server\'s row opens the local folder the copy is of, not the server\'s path', async () => {
        const row = card.session(sessionId);
        await row.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
        const model = (await row.query())?.model;
        expect(model?.['Row.CanOpenFolder']).toBe(true);
        expect(path.resolve(String(model?.['Row.FolderToOpen']))).toBe(path.resolve(mapped.folder));
        await row.hover();
        await row.byId('open-folder').waitFor({ state: 'visible' });
      });

      await test.step('finished: Recent reads the server, then the local folder\'s name', async () => {
        await agent.send({ type: 'prompt', text: 'Fix the build', reply: 'Fixed.', title: 'Fix the build' });
        await agent.send({ type: 'exit' });
        await card.session(sessionId).waitFor({ state: 'detached', timeoutMs: ROW_TIMEOUT_MS });
        if (PLAYED_BACKEND) {
          server.update({ history: [{ sessionId, title: 'Fix the build', cwd: mapped.mapping.serverFolder,
            lastActivity: new Date().toISOString(), agent: 'claude' }] });
        }
        const recent = card.recent(sessionId);
        await recent.waitFor({ state: 'visible', timeoutMs: 60_000 });
        expect(String((await recent.query())?.model?.['Row.Details'])).toMatch(new RegExp(`^${NAME} · remote-repo · `));
      });

      await test.step('Resume starts the same session on the server, in the copy', async () => {
        const recent = card.recent(sessionId);
        await recent.hover();
        await recent.byId('resume').click();
        const resumed = await hub.nthAgent('claude', 1, 90_000);
        expect(resumed.info.args).toEqual(['--resume', sessionId]);
        expect(path.resolve(resumed.info.cwd ?? '')).toBe(path.resolve(mapped.copy));
        await resumed.send({ type: 'exit' });
        await card.session(sessionId).waitFor({ state: 'detached', timeoutMs: ROW_TIMEOUT_MS });
      });

      await test.step('without the mapping Resume starts nothing and says the folder is not kept in step any more', async () => {
        await api.call('folders.unmap', { machineId: mapped.machine.id, folder: mapped.folder, deleteCopy: false });
        const recent = card.recent(sessionId);
        await expect.poll(async () => (await recent.query())?.model?.['Row.LocalFolder'] ?? null, { timeout: ROW_TIMEOUT_MS })
          .toBeNull();
        await recent.hover();
        await recent.byId('resume').click();
        const dialog = await app.dialogs.waitFor();
        expect(dialog.title).toBe('Couldn\'t start the agent');
        expect(dialog.message).toContain('is not kept in step with a folder on this computer any more');
        await app.dialogs.answer(dialog.buttons[0]);
        expect(hub.agentsOf('claude')).toHaveLength(2);
      });
    });
});
