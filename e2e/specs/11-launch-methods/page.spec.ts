import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { defaultLaunchApp, subscriptionLaunchApp } from '../../helpers/db';
import { selectOptions } from '../../pages/settings/settings-window';
import type { Sandbox } from '../../services/sandbox/sandbox';

/** The system's terminal of the OS under test: the method while no default is chosen. */
const SYSTEM = process.platform === 'win32' ? 'windows-terminal'
  : process.platform === 'darwin' ? 'mac-terminal' : 'linux-terminal';

/**
 * A VS Code install the scan finds (its files only: nothing in it runs): the page offers an IDE without the tray's
 * plugin. Windows: the per-user install folder; macOS: the bundle in the sandbox's /Applications; Linux: `code` on PATH.
 */
function fakeVsCode(sandbox: Sandbox): void {
  if (process.platform === 'win32') {
    const home = path.join(sandbox.localAppData, 'Programs', 'Microsoft VS Code');
    fs.mkdirSync(home, { recursive: true });
    fs.writeFileSync(path.join(home, 'Code.exe'), '');
  } else if (process.platform === 'darwin') {
    fs.mkdirSync(path.join(sandbox.root, 'system', 'Applications', 'Visual Studio Code.app', 'Contents'),
      { recursive: true });
  } else {
    fs.writeFileSync(path.join(sandbox.bin, 'code'), '#!/bin/sh\nexit 1\n', { mode: 0o755 });
  }
}

/** An option's value names its app at its end (`claude:main|vscode` on Windows and Linux, the code alone on macOS). */
function optionFor(value: string, code: string): boolean {
  return value === code || value.endsWith(`|${code}`);
}

test.describe('Launch methods: the page', () => {
  test.use({ agents: ['claude'] });

  test('LCH-01 · the system terminal first and checked, every subscription following the default',
    cases('LCH-01', 'LCH-02'), async ({ method: page, card }) => {
      await page.open();

      await test.step('LCH-01: the system terminal heads the list, the only one checked', async () => {
        await expect.poll(async () => (await page.rows())[0]?.id).toBe(`method:${SYSTEM}`);
        const rows = await page.rows();
        expect(rows[0]?.IsDefault).toBe(true);
        expect(rows[0]?.Detail).toMatch(/^system/);
        expect(rows.filter((row) => row.IsDefault)).toHaveLength(1);
      });

      await test.step('LCH-01: the subscription follows the default', async () => {
        const choice = await page.subscriptionChoice('claude:main').waitFor({ state: 'visible' });
        const selected = selectOptions(choice).find((option) => option.value === choice?.selectedValue);
        expect(selected?.text).toMatch(/^Default \(/);
      });

      await test.step('LCH-02: the tile shows the method\'s icon in its corner', async () => {
        await page.settings.cancel.click();
        await card.open();
        await card.tile('main').byId('tile-launch').waitFor({ state: 'visible' });
      });
    });

  test('LCH-04 · a subscription\'s own method is saved, the default stays', cases('LCH-04'), async ({
    method: page, sandbox,
  }) => {
    await page.open();
    const choice = await page.subscriptionChoice('claude:main').waitFor({ state: 'visible' });
    const own = selectOptions(choice).find((option) => optionFor(option.value, SYSTEM));
    expect(own, 'the system terminal is a choice of its own').toBeDefined();
    await page.subscriptionChoice('claude:main').select(own!.value);
    await page.ok.click();

    await expect.poll(() => subscriptionLaunchApp(sandbox, 'claude', 'main')).toBe(SYSTEM);
    expect(defaultLaunchApp(sandbox)).toBeNull();
  });

  test('LCH-06 · an IDE without the plugin holds OK and Apply back', cases('LCH-06'), async ({
    method: page, sandbox,
  }) => {
    fakeVsCode(sandbox);
    await page.open();

    await test.step('the IDE is offered with "Install Plugin"', async () => {
      await page.app('vscode').waitFor({ state: 'visible', match: { 'model.ShowInstall': true } });
      await page.app('vscode').byId('install-plugin').waitFor({ state: 'visible' });
    });

    await test.step('checked, it blocks saving and says why', async () => {
      await page.chooseDefault('vscode');
      await page.blocked.waitFor({ state: 'visible' });
      await page.ok.waitFor({ state: 'disabled' });
      await page.apply.waitFor({ state: 'disabled' });
    });

    await test.step('the system terminal again: OK saves, nothing stored', async () => {
      await page.chooseDefault(SYSTEM);
      await page.ok.waitFor({ state: 'enabled' });
      await page.blocked.waitFor({ state: 'hidden' });
      await page.ok.click();
      expect(defaultLaunchApp(sandbox)).toBeNull();
    });
  });
});
