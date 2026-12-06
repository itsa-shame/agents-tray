import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { waitForLog } from '../../helpers/logs';
import { netCalls } from '../../helpers/net';
import { isWindows } from '../../helpers/paths';
import { claudeVersionsFolder, DOWNLOADS, nativeClaude, ownExecutable, wingetExecutable } from '../../helpers/platform';
import { sleep } from '../../helpers/wait';
import { CLIENT } from '../../services/clients';

const INSTALL_TIMEOUT_MS = 60_000;
const RESCAN_TIMEOUT_MS = 30_000;
/** How long a cancelled question is given to (wrongly) start a terminal anyway. */
const NOTHING_STARTS_MS = 1_500;

test.describe('Installations: installing and removing from the tray', () => {

  test.describe('nothing installed', () => {
    test('VER-38 · Install… installs the agent in a terminal; the page and the card pick it up', cases('VER-38'), async ({
      card, hub, installations: page, sandbox,
    }) => {
      test.setTimeout(150_000);
      const codex = ownExecutable(sandbox, 'codex');
      await page.open();
      await page.chooseAgent('Codex');
      await page.installMethod.waitFor({ state: 'visible', match: { selectedValue: 'Standalone' } });
      await page.install.click();

      await test.step('the terminal runs the CLI\'s install, which shows and runs the agent\'s own installer', async () => {
        await expect.poll(() => hub.terminalRequests().length).toBe(1);
        const [terminal] = hub.terminalRequests();
        expect(terminal.arguments).toEqual(['install', '--agent', 'codex', '--method', 'standalone']);
        expect(path.resolve(terminal.folder)).toBe(path.resolve(sandbox.home));
        await waitForLog(sandbox, 'backend', 'install: codex with standalone');
        await waitForLog(sandbox, 'cli', 'Agents tray: installing Codex (standalone installer)');
        await waitForLog(sandbox, 'cli', `> ${CLIENT.installScriptCommand(hub.url, 'codex')}`);
        await waitForLog(sandbox, 'cli', `Done: Codex 0.172.0 at ${codex}. The tray shows it within a minute.`, INSTALL_TIMEOUT_MS);
        await waitForLog(sandbox, 'cli', 'Press Enter to close this window.');
        expect(netCalls(hub)).toEqual(expect.arrayContaining([
          DOWNLOADS.installScript('codex'),
          'GET releases.openai.com/codex/channels/latest',
          DOWNLOADS.codexPackage('0.172.0'),
        ]));
      });

      await test.step('without closing the settings: the install shows, Version replaces Install', async () => {
        await page.waitForRow({ Executable: codex, Method: 'standalone installer', Version: '0.172.0' }, RESCAN_TIMEOUT_MS);
        expect((await page.agentOptions()).find((option) => option.value === 'Codex')?.text).toBe('Codex');
        await page.target.waitFor({ state: 'visible' });
        await page.installMethod.waitFor({ state: 'hidden' });
      });

      await test.step('the card offers the agent within a minute', async () => {
        await page.cancel.click();
        await card.open();
        await card.tile('codex').waitFor({ state: 'visible', timeoutMs: INSTALL_TIMEOUT_MS });
      });
    });
  });

  test.describe('Claude installed natively', () => {
    test.use({ agents: ['claude'] });

    test('VER-40 · Uninstall… asks first, then removes the install in a terminal; settings and sign-in stay',
      cases('VER-40'), async ({ app, hub, installations: page, sandbox }) => {
        const native = nativeClaude(sandbox);
        const versions = claudeVersionsFolder(sandbox);
        await page.open();
        await page.selectRow(native);
        await page.uninstallHelp.waitFor({ text: `Uninstalling the selected install removes: ${native}, ${versions}` });

        await test.step('Step 1: the question, and Cancel starts nothing', async () => {
          await page.uninstall.click();
          expect(await app.dialogs.waitFor()).toMatchObject({
            dialog: 'confirm',
            title: 'Uninstall Claude?',
            message: `Claude at ${native} is removed in a terminal. Its settings, sign-ins and sessions stay.`,
            buttons: ['Uninstall', 'Cancel'],
          });
          await app.dialogs.answer('Cancel');
          await sleep(NOTHING_STARTS_MS);
          expect(hub.terminalRequests()).toHaveLength(0);
        });

        await test.step('Step 2: Uninstall runs the CLI\'s uninstall, which removes exactly the installer\'s files', async () => {
          await page.uninstall.click();
          await app.dialogs.waitFor();
          await app.dialogs.answer('Uninstall');
          await expect.poll(() => hub.terminalRequests().length).toBe(1);
          expect(hub.terminalRequests()[0].arguments).toEqual(['uninstall', '--agent', 'claude', '--install', native]);
          await waitForLog(sandbox, 'backend', `uninstall: claude Native ${native}`);
          await waitForLog(sandbox, 'cli', 'Agents tray: uninstalling Claude 2.1.0 (native installer)');
          await waitForLog(sandbox, 'cli', `Removed ${native}`);
          await waitForLog(sandbox, 'cli', `Removed ${versions}`);
          await waitForLog(sandbox, 'cli', `Done: Claude is no longer installed at ${native}.`);
        });

        await test.step('Step 4: the page shows the agent missing again; its settings folder stays', async () => {
          await page.notInstalled.waitFor({ state: 'visible', timeoutMs: RESCAN_TIMEOUT_MS });
          expect((await page.agentOptions()).find((option) => option.value === 'Claude')?.text).toBe('Claude (not installed)');
          await page.installMethod.waitFor({ state: 'visible', match: { selectedValue: 'Native' } });
          expect(fs.existsSync(native)).toBe(false);
          expect(fs.existsSync(versions)).toBe(false);
          // The status line is in it too.
          expect(fs.existsSync(path.join(sandbox.home, '.claude', 'settings.json'))).toBe(true);
        });
      });
  });

  test.describe('nothing installed, WinGet present', () => {
    test.skip(!isWindows, 'WinGet exists on Windows only.');
    test.use({ tools: isWindows ? ['winget'] : [] });

    test('VER-38 · with WinGet: the tray installs and removes a WinGet package through winget', cases('VER-38', 'VER-40'),
      async ({ app, hub, installations: page, sandbox }) => {
        const winget = wingetExecutable(sandbox);
        await page.open();
        await page.chooseAgent('Antigravity');
        await page.installMethod.select('WinGet');
        await page.installHelp.waitFor({ text: `Opens a terminal running: ${winget} install --id Google.AntigravityCLI --exact` });

        const executable = await test.step('VER-38: Install… runs winget, which reads its source and downloads', async () => {
          await page.install.click();
          await expect.poll(() => hub.terminalRequests().length).toBe(1);
          expect(hub.terminalRequests()[0].arguments).toEqual(['install', '--agent', 'antigravity', '--method', 'winget']);
          await waitForLog(sandbox, 'cli', `> ${winget} install --id Google.AntigravityCLI --exact`);
          await waitForLog(sandbox, 'cli', 'Done: Antigravity 1.5.18 at ', INSTALL_TIMEOUT_MS);
          // WinGet read its source, then downloaded the installer the manifest names.
          expect(netCalls(hub)).toEqual(expect.arrayContaining([
            'GET cdn.winget.microsoft.com/cache/packages/Google.AntigravityCLI/versionData.mszyml',
            'GET cdn.winget.microsoft.com/cache/manifests/g/Google/AntigravityCLI/1.5.18/Google.AntigravityCLI.merged.yaml',
            'GET storage.googleapis.com/antigravity-public/antigravity-cli/1.5.18-20261201.1/windows-x64/cli_windows_x64.exe',
          ]));
          return (await page.waitForRow({ Method: 'WinGet', Version: '1.5.18' }, RESCAN_TIMEOUT_MS)).Executable;
        });

        await test.step('VER-40: Uninstall… runs winget uninstall; the agent is missing again', async () => {
          await page.selectRow(executable);
          await page.uninstallHelp.waitFor({
            text: `Uninstalling the selected install opens a terminal running: ${winget} uninstall --id Google.AntigravityCLI --exact`,
          });
          await page.uninstall.click();
          await app.dialogs.waitFor();
          await app.dialogs.answer('Uninstall');
          await expect.poll(() => hub.terminalRequests().length).toBe(2);
          expect(hub.terminalRequests()[1].arguments).toEqual(['uninstall', '--agent', 'antigravity', '--install', executable]);
          await waitForLog(sandbox, 'cli', `> ${winget} uninstall --id Google.AntigravityCLI --exact`);
          await waitForLog(sandbox, 'cli', `Done: Antigravity is no longer installed at ${executable}.`);
          await page.notInstalled.waitFor({ state: 'visible', timeoutMs: RESCAN_TIMEOUT_MS });
        });
      });
  });
});
