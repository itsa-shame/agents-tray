import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { git, makeRepository, readIfThere, tryGit } from '../../services/remote/git-repo';
import { addMachine, type FolderInfo, mapFolder, waitForFolder } from '../../services/remote/remote-api';
import { launchOnServer } from '../../services/remote/server-launch';
import { workFolder } from '../../services/sandbox/sandbox';

/**
 * A server's folders in Settings › Machines (docs/testing/windows/12-remote-agents.md REM-18, REM-19; docs/remote-agents/
 * ui.md): edits both ways, a conflict of each shape resolved each way, a branch moved on both sides, the card's mark and
 * Resolve; the own patterns, Sync now, and ending a mapping keeping or deleting the copy.
 */
test.use({ remote: true });

const NAME = 'build box';
const SYNC_TIMEOUT_MS = 30_000;

/** Waits until a file on one side reads that text (null: until it is gone). */
async function arrives(file: string, text: string | null): Promise<void> {
  await expect.poll(() => readIfThere(file), { timeout: SYNC_TIMEOUT_MS }).toBe(text);
}

/** Both sides changed apart (the sync held), then let go: the conflicts it finds. */
function writeApart(write: () => void, server: { update: (change: { holdSync: boolean }) => void }): void {
  server.update({ holdSync: true });
  write();
  server.update({ holdSync: false });
}

test.describe('Remote agents: folders', () => {
  test('REM-18 · edits both ways; a conflict of each shape kept each way; a branch moved on both sides; the card\'s mark',
    cases('REM-18'), async ({ api, card, hub, machines, server, sandbox }) => {
      test.setTimeout(360_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      const repo = workFolder(sandbox, 'remote-repo');
      makeRepository(repo, { 'README.md': '# remote repo\n', 'a1.txt': 'base\n', 'a2.txt': 'base\n' });
      await mapFolder(api, machine.id, repo);
      const mapping = await waitForFolder(api, repo, (state: FolderInfo) => state.activity === 'inStep');
      const copy = server.onDisk(mapping.serverFolder);
      await arrives(path.join(copy, 'a1.txt'), 'base\n');

      await test.step('an edit here arrives there, and one there arrives here', async () => {
        fs.writeFileSync(path.join(repo, 'README.md'), '# edited here\n');
        await arrives(path.join(copy, 'README.md'), '# edited here\n');
        fs.writeFileSync(path.join(copy, 'notes.txt'), 'from the server\n');
        await arrives(path.join(repo, 'notes.txt'), 'from the server\n');
      });

      await test.step('six conflicts, two of each shape: the folder counts them, the details list each in words', async () => {
        writeApart(() => {
          fs.writeFileSync(path.join(repo, 'a1.txt'), 'changed here\n');
          fs.writeFileSync(path.join(copy, 'a1.txt'), 'changed there\n');
          fs.writeFileSync(path.join(repo, 'a2.txt'), 'changed here\n');
          fs.writeFileSync(path.join(copy, 'a2.txt'), 'changed there\n');
          fs.writeFileSync(path.join(repo, 'n1.txt'), 'made here\n');
          fs.writeFileSync(path.join(copy, 'n1.txt'), 'made there\n');
          fs.writeFileSync(path.join(repo, 'n2.txt'), 'made here\n');
          fs.writeFileSync(path.join(copy, 'n2.txt'), 'made there\n');
          fs.writeFileSync(path.join(repo, 'k1'), 'a file here\n');
          fs.mkdirSync(path.join(copy, 'k1'));
          fs.writeFileSync(path.join(copy, 'k1', 'inside.txt'), 'a folder there\n');
          fs.mkdirSync(path.join(repo, 'k2'));
          fs.writeFileSync(path.join(repo, 'k2', 'inside.txt'), 'a folder here\n');
          fs.writeFileSync(path.join(copy, 'k2'), 'a file there\n');
        }, server);
        await waitForFolder(api, repo, (state) => state.conflicts.length === 6, 60_000);
        await machines.open();
        await machines.openFolders(machine.id);
        await machines.selectFolder(repo);
        await machines.waitForFolderState(repo, (state) => state === '6 conflicts');
        if (await machines.hasFolderPages()) {
          // The edits above went both ways: the row and the details say when the last ones came and from where.
          const side = /from (this computer|the server|both sides)/;
          expect((await machines.folderRows())[0].Synced).toMatch(new RegExp(`^\\d{2}:\\d{2}, ${side.source}$`));
          await machines.folder.files.waitFor({ state: 'visible', contains: 'changes came from' });
          expect((await machines.folder.history.query())?.text).toMatch(/moved yet|branches and tags came from/);
        }
        expect((await machines.folderRows())[0].Level).toBe('Critical');
        const listed = await machines.folder.conflicts();
        expect(Object.fromEntries(listed.map((row) => [row.id, row.Text]))).toEqual({
          'conflict:a1.txt': 'changed on both sides', 'conflict:a2.txt': 'changed on both sides',
          'conflict:n1.txt': 'made on both sides', 'conflict:n2.txt': 'made on both sides',
          'conflict:k1': 'a file on one side, a folder on the other', 'conflict:k2': 'a file on one side, a folder on the other',
        });
      });

      await test.step('the card: a session in that folder carries "files: conflicts" after the server; Resolve opens the folder', async () => {
        const { agent } = await launchOnServer(api, hub, { machine, folder: repo, mapping, copy });
        await card.open();
        const row = card.session(agent.info.sessionId!);
        await row.waitFor({ state: 'visible', timeoutMs: SYNC_TIMEOUT_MS });
        await expect.poll(async () => String((await row.query())?.model?.['Row.Details']), { timeout: SYNC_TIMEOUT_MS })
          .toMatch(new RegExp(`^${NAME} · files: conflicts · `));
        await row.hover();
        await row.byId('resolve').click();
        await machines.settings.attach();
        await machines.folderRow(repo).waitFor({ match: { 'model.IsSelected': true } });
        await machines.folder.conflict('a1.txt').waitFor({ state: 'visible' });
      });

      await test.step('each shape kept each way: the winner on both sides, the server\'s loser set aside there', async () => {
        const keep = async (name: string, side: 'local' | 'server'): Promise<void> => {
          await machines.folder.keep(machines.folder.conflict(name), side);
          await machines.folder.conflict(name).waitFor({ state: 'detached', timeoutMs: SYNC_TIMEOUT_MS });
        };
        await keep('a1.txt', 'local');
        await arrives(path.join(copy, 'a1.txt'), 'changed here\n');
        await keep('a2.txt', 'server');
        await arrives(path.join(repo, 'a2.txt'), 'changed there\n');
        await keep('n1.txt', 'local');
        await arrives(path.join(copy, 'n1.txt'), 'made here\n');
        await keep('n2.txt', 'server');
        await arrives(path.join(repo, 'n2.txt'), 'made there\n');
        await keep('k1', 'local');
        await arrives(path.join(copy, 'k1'), 'a file here\n');
        await keep('k2', 'server');
        await arrives(path.join(repo, 'k2'), 'a file there\n');
        await waitForFolder(api, repo, (state) => state.conflicts.length === 0 && state.activity === 'inStep', 60_000);
        await machines.waitForFolderState(repo, (state) => state === 'in step');
        const aside = path.join(server.dataFolder(), 'folders', 'aside');
        const setAside = filesUnder(aside).map((file) => fs.readFileSync(file, 'utf8'));
        expect(setAside).toEqual(expect.arrayContaining(['changed there\n', 'made there\n']));
      });

      await test.step('a branch moved on both sides: counted with the conflicts, Keep the server\'s; the local one kept', async () => {
        git(repo, 'add', '-A');
        git(repo, 'commit', '-q', '-m', 'here');
        const local = git(repo, 'rev-parse', 'HEAD');
        await expect.poll(() => tryGit(copy, 'rev-parse', 'HEAD'), { timeout: 60_000 }).not.toBeNull();
        fs.writeFileSync(path.join(copy, 'there.txt'), 'there\n');
        git(copy, 'add', 'there.txt');
        git(copy, 'commit', '-q', '-m', 'there');
        const remote = git(copy, 'rev-parse', 'HEAD');
        await machines.folder.exchange.click();
        await machines.folder.diverged('refs/heads/main').waitFor({ state: 'visible', timeoutMs: 60_000 });
        const row = (await machines.folder.conflicts()).find((found) => found.id === 'diverged:refs/heads/main');
        expect(row?.Text).toContain('main moved on both sides');
        expect(row?.Text).toContain(`refs/agents-tray/${machine.id}/heads/main`);
        expect((await machines.folderRows())[0].State).toMatch(/conflict/);
        await machines.folder.keep(machines.folder.diverged('refs/heads/main'), 'server');
        await machines.folder.diverged('refs/heads/main').waitFor({ state: 'detached', timeoutMs: 60_000 });
        await expect.poll(() => git(repo, 'rev-parse', 'refs/heads/main'), { timeout: 60_000 }).toBe(remote);
        expect(git(copy, 'rev-parse', 'refs/heads/main')).toBe(remote);
        expect(git(repo, 'for-each-ref', '--format=%(objectname)', 'refs/agents-tray/kept/')).toContain(local);
        if (await machines.hasFolderPages()) {
          // The branch came from the server's side just now.
          await machines.folder.history.waitFor({
            state: 'visible', contains: 'branches and tags came from the server', timeoutMs: 60_000,
          });
        }
      });

      await test.step('the Mutagen page: the tool, its daemon and the folder\'s session', async () => {
        if (!(await machines.hasFolderPages())) return;

        await machines.openMutagen();
        expect((await machines.mutagenVersion.query())?.text).toMatch(/^\d+\.\d+\.\d+$/);
        await machines.mutagenDaemon.waitFor({ state: 'visible', text: 'running' });
        const sessions = await machines.mutagenSessions();
        expect(sessions).toHaveLength(1);
        expect(path.resolve(sessions[0].Folder)).toBe(path.resolve(repo));
        expect(sessions[0].Server).toBe(NAME);
        expect(sessions[0].Status).toMatch(/^watching/);
        expect(sessions[0].Detail).toContain('sync_');
      });
    });

  test('REM-19 · own patterns saved and checked, Sync now, stop keeping in step keeping the copy, then deleting it',
    cases('REM-19'), async ({ api, app, folderReview, machines, server, sandbox }) => {
      test.setTimeout(300_000);
      const machine = await addMachine(api, server, ['claude'], NAME);
      const repo = workFolder(sandbox, 'remote-repo');
      makeRepository(repo, { 'README.md': '# remote repo\n' });
      await mapFolder(api, machine.id, repo);
      const mapping = await waitForFolder(api, repo, (state: FolderInfo) => state.activity === 'inStep');
      const copy = server.onDisk(mapping.serverFolder);
      await machines.open();
      await machines.openFolders(machine.id);
      await machines.selectFolder(repo);

      await test.step('*.log saved: a new .log file stays here while another file goes', async () => {
        await machines.folder.savePatternLines(['*.log']);
        await expect.poll(async () => (await api.call<Array<FolderInfo & { ignores: string[] }>>('folders.list'))[0].ignores)
          .toContain('*.log');
        await machines.settings.sheet.waitClosed('patterns');
        await machines.folder.patternsSummary.waitFor({ text: 'Own patterns: 1' });
        // Saved, the session is made again with the patterns (Mutagen reads them when a session is made).
        await expect.poll(() => server.calls('mutagen', 'create').length, { timeout: SYNC_TIMEOUT_MS }).toBe(2);
        await waitForFolder(api, repo, (state) => state.activity === 'inStep');
        fs.writeFileSync(path.join(repo, 'debug.log'), 'stays here\n');
        fs.writeFileSync(path.join(repo, 'goes.txt'), 'goes there\n');
        await arrives(path.join(copy, 'goes.txt'), 'goes there\n');
        expect(fs.existsSync(path.join(copy, 'debug.log'))).toBe(false);
      });

      await test.step('a line that is no pattern is refused in the sheet; nothing is saved, Cancel drops it', async () => {
        await machines.folder.savePatternLines(['*.log', '[broken']);
        await machines.folder.patternsError.waitFor({ state: 'visible', text: 'Not a pattern: [broken' });
        const saved = (await api.call<Array<{ ignores: string[] }>>('folders.list'))[0].ignores;
        expect(saved).not.toContain('[broken');
        await machines.settings.sheet.dismiss('patterns');
        await machines.folder.patternsSummary.waitFor({ text: 'Own patterns: 1' });
      });

      await test.step('Sync now exchanges the history at once', async () => {
        fs.writeFileSync(path.join(repo, 'more.txt'), 'more\n');
        git(repo, 'add', '-A');
        git(repo, 'commit', '-q', '-m', 'more');
        const head = git(repo, 'rev-parse', 'HEAD');
        await machines.folder.exchange.click();
        await expect.poll(() => tryGit(copy, 'rev-parse', 'HEAD'), { timeout: 60_000 }).toBe(head);
      });

      await test.step('− and Keep the copy: the row goes, the copy stays, the folder here is untouched', async () => {
        await machines.unmapFolder.click();
        const dialog = await app.dialogs.waitFor();
        expect(dialog.title).toBe('Stop keeping remote-repo in step?');
        expect(dialog.message).toBe(`The folder here stays as it is. The copy on ${NAME} can stay there or be deleted.`);
        await app.dialogs.answer('Keep the copy');
        await machines.folderRow(repo).waitFor({ state: 'detached', timeoutMs: SYNC_TIMEOUT_MS });
        await machines.noFolders.waitFor({ state: 'visible' });
        expect(readIfThere(path.join(copy, 'README.md'))).toBe('# remote repo\n');
        expect(readIfThere(path.join(repo, 'debug.log'))).toBe('stays here\n');
      });

      await test.step('mapped again from +: the review (Copy), then − and Delete the copy: gone there, kept here', async () => {
        await app.picker.answer(repo);
        await machines.addFolder.click();
        expect(await folderReview.waitOpen()).toBe(`Copy folder to ${NAME}`);
        await folderReview.confirm.waitFor({ text: 'Copy' });
        await folderReview.confirmWith();
        await machines.folderRow(repo).waitFor({ state: 'visible', timeoutMs: SYNC_TIMEOUT_MS });
        const again = await waitForFolder(api, repo, (state: FolderInfo) => state.activity === 'inStep');
        await machines.selectFolder(repo);
        await machines.unmapFolder.click();
        await app.dialogs.waitFor();
        await app.dialogs.answer('Delete the copy');
        await machines.folderRow(repo).waitFor({ state: 'detached', timeoutMs: SYNC_TIMEOUT_MS });
        await expect.poll(() => fs.existsSync(server.onDisk(again.serverFolder)), { timeout: SYNC_TIMEOUT_MS }).toBe(false);
        expect(readIfThere(path.join(repo, 'README.md'))).toBe('# remote repo\n');
      });

      await test.step('a session that does not end: Delete the copy keeps it and says why, the folder here is untouched', async () => {
        await mapFolder(api, machine.id, repo);
        const last = await waitForFolder(api, repo, (state: FolderInfo) => state.activity === 'inStep');
        await machines.selectFolder(repo);
        server.update({ keepSessions: true });
        await machines.unmapFolder.click();
        await app.dialogs.waitFor();
        await app.dialogs.answer('Delete the copy');
        await expect.poll(async () => (await app.dialogs.waitFor()).message, { timeout: SYNC_TIMEOUT_MS })
          .toContain('was kept: its synchronization did not end');
        await app.dialogs.answer('OK');
        expect(readIfThere(path.join(server.onDisk(last.serverFolder), 'README.md'))).toBe('# remote repo\n');
        expect(readIfThere(path.join(repo, 'README.md'))).toBe('# remote repo\n');
        server.update({ keepSessions: false });
      });
    });
});

function filesUnder(folder: string): string[] {
  if (!fs.existsSync(folder)) return [];
  return fs.readdirSync(folder, { withFileTypes: true }).flatMap((entry) => {
    const full = path.join(folder, entry.name);
    return entry.isDirectory() ? filesUnder(full) : [full];
  });
}
