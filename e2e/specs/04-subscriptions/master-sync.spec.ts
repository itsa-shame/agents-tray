import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { account } from '../../helpers/db';

const SYNC_TIMEOUT_MS = 15_000;

test.describe('Subscriptions: the master and the sync with it', () => {
  test.use({ agents: ['claude'] });

  test('SUB-44 · each agent has one master: the main one at first; a removed master gives way to the main one',
    cases('SUB-44'), async ({ api, sandbox, subscriptions }) => {
      await api.call('subscriptions.addWithFolder', { agent: 'claude', name: 'Team', items: [] });
      await subscriptions.open();
      await subscriptions.chooseAgent('Claude');

      await test.step('"Main" is marked; the master itself cannot become the master or be synced', async () => {
        await subscriptions.row('main').byId('master').waitFor({ state: 'visible' });
        expect((await subscriptions.row('team').byId('master').query())?.visible ?? false).toBe(false);
        await subscriptions.selectRow('main');
        await subscriptions.makeMaster.waitFor({ state: 'disabled' });
        await subscriptions.takeFromMaster.waitFor({ state: 'disabled' });
        await subscriptions.giveToMaster.waitFor({ state: 'disabled' });
      });

      await test.step('Make master moves the mark to "Team" and the store follows', async () => {
        await subscriptions.selectRow('team');
        await subscriptions.makeMaster.click();
        await subscriptions.row('team').byId('master').waitFor({ state: 'visible' });
        expect((await subscriptions.row('main').byId('master').query())?.visible ?? false).toBe(false);
        expect(account(sandbox, 'team')?.is_master).toBe(1);
        expect(account(sandbox, 'main')?.is_master).toBe(0);
      });

      await test.step('removing the master gives the mark back to "Main"', async () => {
        await api.call('subscriptions.remove', { id: 'team' });
        await subscriptions.row('main').byId('master').waitFor({ state: 'visible' });
      });
    });

  test('SUB-45 · Take from master mirrors the ticked items with a preview and a backup; Give to master the other way',
    cases('SUB-45'), async ({ api, sandbox, subscriptions }) => {
      const main = path.join(sandbox.home, '.claude');
      const team = path.join(sandbox.dataDir, 'claude', 'team');
      await api.call('subscriptions.addWithFolder', { agent: 'claude', name: 'Team', items: [] });
      fs.mkdirSync(path.join(main, 'rules'), { recursive: true });
      fs.writeFileSync(path.join(main, 'rules', 'a.md'), 'from the master\n');
      fs.mkdirSync(path.join(team, 'rules'), { recursive: true });
      fs.writeFileSync(path.join(team, 'rules', 'b.md'), 'only in Team\n');
      await subscriptions.open();
      await subscriptions.chooseAgent('Claude');
      const sync = subscriptions.syncForm;

      await test.step('the sheet lists what the ticked items change; a tick filters it', async () => {
        await subscriptions.selectRow('team');
        await subscriptions.takeFromMaster.click();
        await subscriptions.sheet.waitOpen('sync');
        await sync.title.waitFor({ contains: 'Team' });
        await sync.item('claude-rules').waitFor({ match: { isChecked: true }, timeoutMs: SYNC_TIMEOUT_MS });
        await sync.review(SYNC_TIMEOUT_MS);
        await expect.poll(() => sync.changeLines(), { timeout: SYNC_TIMEOUT_MS })
          .toEqual(['added · rules/a.md', 'removed · rules/b.md']);
        await sync.apply.waitFor({ state: 'enabled' });
        await sync.backToItems();
        await sync.item('claude-rules').click();
        await sync.review();
        await sync.nothing.waitFor({ state: 'visible' });
        await sync.apply.waitFor({ state: 'disabled' });
        await sync.backToItems();
        await sync.item('claude-rules').click();
        await sync.review();
        await sync.apply.waitFor({ state: 'enabled' });
      });

      await test.step('Sync mirrors the rules into Team and backs up what it removed', async () => {
        await sync.apply.click();
        await sync.done.waitFor({ state: 'visible', timeoutMs: SYNC_TIMEOUT_MS });
        expect(fs.readFileSync(path.join(team, 'rules', 'a.md'), 'utf8')).toBe('from the master\n');
        expect(fs.existsSync(path.join(team, 'rules', 'b.md'))).toBe(false);
        const backups = fs.readdirSync(path.join(sandbox.dataDir, 'sync-backups'));
        expect(backups).toHaveLength(1);
        expect(backups[0]).toMatch(/-claude-team$/);
        expect(fs.readFileSync(path.join(sandbox.dataDir, 'sync-backups', backups[0], 'rules', 'b.md'), 'utf8'))
          .toBe('only in Team\n');
        await sync.cancel.click();
        await subscriptions.sheet.waitClosed('sync');
      });

      await test.step('Give to master copies Team\'s change into the main folder', async () => {
        fs.writeFileSync(path.join(team, 'rules', 'a.md'), 'changed in Team\n');
        await subscriptions.selectRow('team');
        await subscriptions.giveToMaster.click();
        await subscriptions.sheet.waitOpen('sync');
        await sync.review(SYNC_TIMEOUT_MS);
        await expect.poll(() => sync.changeLines(), { timeout: SYNC_TIMEOUT_MS }).toEqual(['replaced · rules/a.md']);
        await sync.apply.click();
        await sync.done.waitFor({ state: 'visible', timeoutMs: SYNC_TIMEOUT_MS });
        expect(fs.readFileSync(path.join(main, 'rules', 'a.md'), 'utf8')).toBe('changed in Team\n');
      });
    });
});
