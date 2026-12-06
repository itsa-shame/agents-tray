import { spawn } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { TrayApp } from '../lib/app';
import { generalSettings, querySettings } from '../lib/db';
import { expect, test } from '../lib/fixtures';
import { logMessages } from '../lib/logs';
import { appExecutable } from '../lib/paths';
import { processEnv } from '../lib/sandbox';
import { workFolder } from '../lib/sessions';

const SECOND_START_TIMEOUT_MS = 30_000;

test.describe('Single instance', () => {
  test('INS-23: a second start opens the running app\'s card and ends at once', async ({ app, sandbox }) => {
    const shown = () => app.client.journal.filter((entry) => entry.action === 'card-shown').length;
    expect(shown()).toBe(0);

    const second = spawn(appExecutable(), [], { cwd: sandbox.home, env: processEnv(sandbox), stdio: 'ignore' });
    const exitCode = await new Promise<number | null>((resolve, reject) => {
      const timer = setTimeout(() => {
        second.kill();
        reject(new Error(`The second start did not end within ${SECOND_START_TIMEOUT_MS} ms.`));
      }, SECOND_START_TIMEOUT_MS);
      second.once('exit', (code) => { clearTimeout(timer); resolve(code); });
    });
    expect(exitCode).toBe(0);

    // The running app showed its card; it still runs, the only one.
    await expect.poll(shown).toBe(1);
    await app.window('card').byId('card-settings').waitFor({ state: 'visible' });
    expect(app.process.exitCode).toBeNull();
  });
});

test.describe('Upgrade from 0.8.0', () => {
  test('INS-30: the first start imports config.json and accounts.json and renames them; a later config.json is not imported', async ({
    sandbox,
  }, testInfo) => {
    // What 0.8.0 left in the data folder: Russian, a pinned folder, new tabs; the main subscription renamed and a
    // Codex one added.
    const pinned = workFolder(sandbox, 'site-a');
    const config = path.join(sandbox.dataDir, 'config.json');
    const accounts = path.join(sandbox.dataDir, 'accounts.json');
    fs.mkdirSync(sandbox.dataDir, { recursive: true });
    fs.writeFileSync(config, JSON.stringify({ language: 'ru', defaultFolder: pinned, terminal: 'newTab' }));
    fs.writeFileSync(accounts, JSON.stringify({
      defaultAccountId: 'main',
      accounts: [
        { id: 'main', name: 'Personal', isMain: true, createdAt: '2026-11-17T10:00:00+00:00' },
        { id: 'work', name: 'Work', isMain: false, agent: 'codex', createdAt: '2026-11-20T10:00:00+00:00' },
      ],
    }));

    // Step 1-2: the first start of the new version.
    const first = await TrayApp.launch(sandbox, { artifactsDir: testInfo.outputPath('engine', 'first-start') });
    try {
      expect(fs.existsSync(config)).toBe(false);
      expect(fs.existsSync(`${config}.imported`)).toBe(true);
      expect(fs.existsSync(accounts)).toBe(false);
      expect(fs.existsSync(`${accounts}.imported`)).toBe(true);
      expect(logMessages(sandbox, 'app')).toEqual(expect.arrayContaining([
        expect.stringContaining('settings: imported config.json into the database'),
        expect.stringContaining('settings: imported accounts.json into the database'),
      ]));
      expect(generalSettings(sandbox)).toMatchObject({ language: 'ru', terminal: 'newTab', pinned_folder: pinned });
      const imported = querySettings<{ account_id: string; name: string; agent: string; is_main: number }>(sandbox,
        'select a.account_id, a.name, a.agent, a.is_main from accounts a order by a.agent, a.is_main desc, a.account_id');
      expect(imported).toEqual(expect.arrayContaining([
        { account_id: 'main', name: 'Personal', agent: 'claude', is_main: 1 },
        { account_id: 'work', name: 'Work', agent: 'codex', is_main: 0 },
      ]));
    } finally {
      await first.stop();
    }

    // Step 3: a config.json written later is left alone while the database has settings.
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
