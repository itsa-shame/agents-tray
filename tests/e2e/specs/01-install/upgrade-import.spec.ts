import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { accounts, generalSettings } from '../../helpers/db';
import { logMessages } from '../../helpers/logs';
import { TrayApp } from '../../services/app/tray-app';
import { workFolder } from '../../services/sandbox/sandbox';

test.describe('Upgrade from 0.8.0', () => {
  test('INS-30 · the first start imports config.json and accounts.json and renames them; a later config.json is not imported',
    cases('INS-30'), async ({ sandbox }, testInfo) => {
      // What 0.8.0 left in the data folder: Russian, a pinned folder, new tabs; the main subscription renamed and a
      // Codex one added.
      const pinned = workFolder(sandbox, 'site-a');
      const config = path.join(sandbox.dataDir, 'config.json');
      const accountsFile = path.join(sandbox.dataDir, 'accounts.json');
      fs.mkdirSync(sandbox.dataDir, { recursive: true });
      fs.writeFileSync(config, JSON.stringify({ language: 'ru', defaultFolder: pinned, terminal: 'newTab' }));
      fs.writeFileSync(accountsFile, JSON.stringify({
        defaultAccountId: 'main',
        accounts: [
          { id: 'main', name: 'Personal', isMain: true, createdAt: '2026-11-17T10:00:00+00:00' },
          { id: 'work', name: 'Work', isMain: false, agent: 'codex', createdAt: '2026-11-20T10:00:00+00:00' },
        ],
      }));

      await test.step('Steps 1-2: the first start of the new version imports both files', async () => {
        const first = await TrayApp.launch(sandbox, { artifactsDir: testInfo.outputPath('engine', 'first-start') });
        try {
          expect(fs.existsSync(config)).toBe(false);
          expect(fs.existsSync(`${config}.imported`)).toBe(true);
          expect(fs.existsSync(accountsFile)).toBe(false);
          expect(fs.existsSync(`${accountsFile}.imported`)).toBe(true);
          expect(logMessages(sandbox, 'app')).toEqual(expect.arrayContaining([
            expect.stringContaining('settings: imported config.json into the database'),
            expect.stringContaining('settings: imported accounts.json into the database'),
          ]));
          expect(generalSettings(sandbox)).toMatchObject({ language: 'ru', terminal: 'newTab', pinned_folder: pinned });
          expect(accounts(sandbox).map(({ account_id, name, agent, is_main }) => ({ account_id, name, agent, is_main })))
            .toEqual(expect.arrayContaining([
              { account_id: 'main', name: 'Personal', agent: 'claude', is_main: 1 },
              { account_id: 'work', name: 'Work', agent: 'codex', is_main: 0 },
            ]));
        } finally {
          await first.stop();
        }
      });

      await test.step('Step 3: a config.json written later is left alone while the database has settings', async () => {
        fs.writeFileSync(config, JSON.stringify({ language: 'en' }));
        const second = await TrayApp.launch(sandbox, { artifactsDir: testInfo.outputPath('engine', 'second-start') });
        try {
          expect(fs.existsSync(config)).toBe(true);
          expect(generalSettings(sandbox)?.language).toBe('ru');
        } finally {
          await second.stop();
        }
      });
    });
});
