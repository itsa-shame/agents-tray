import * as fs from 'node:fs';
import * as path from 'node:path';
import { netCalls } from '../lib/expectNet';
import { expect, test } from '../lib/fixtures';
import { waitForLog } from '../lib/logs';
import { isWindows } from '../lib/paths';
import { scriptCommandLine, terminalRequests, VersionsPage } from '../lib/versionsPage';

test.describe('Installations: installing and removing from the tray', () => {
  test.skip(!isWindows, 'Windows paths and tools; Linux and macOS come with their heads (phase 6).');

  test.describe('nothing installed', () => {
    test('VER-38: Install… installs the agent in a terminal; the page and the card pick it up', async ({
      app, hub, sandbox,
    }) => {
      test.setTimeout(150_000);
      const codex = path.join(sandbox.localAppData, 'Programs', 'OpenAI', 'Codex', 'bin', 'codex.exe');
      const page = await VersionsPage.open(app);
      await page.chooseAgent('Codex');
      await page.installMethod.waitFor({ state: 'visible', match: { selectedValue: 'Standalone' } });
      await page.install.click();

      // The terminal runs the CLI's install, which shows and runs the agent's own installer.
      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      const [terminal] = terminalRequests(hub);
      expect(terminal.arguments).toEqual(['install', '--agent', 'codex', '--method', 'standalone']);
      expect(path.resolve(terminal.folder)).toBe(path.resolve(sandbox.home));
      await waitForLog(sandbox, 'app', 'install: codex with standalone');
      await waitForLog(sandbox, 'cli', 'Agents tray: installing Codex (standalone installer)');
      await waitForLog(sandbox, 'cli', `> ${scriptCommandLine(hub.url, 'https://chatgpt.com/codex/install.ps1')}`);
      await waitForLog(sandbox, 'cli', `Done: Codex 0.172.0 at ${codex}. The tray shows it within a minute.`, 60_000);
      await waitForLog(sandbox, 'cli', 'Press Enter to close this window.');
      expect(netCalls(hub)).toEqual(expect.arrayContaining([
        'GET chatgpt.com/codex/install.ps1',
        'GET releases.openai.com/codex/channels/latest',
        'GET releases.openai.com/codex/releases/0.172.0/codex-package-x86_64-pc-windows-msvc.tar.gz',
      ]));

      // Without closing the settings: the install shows, the Version section replaces the Install one.
      await page.waitForRow({ Executable: codex, Method: 'standalone installer', Version: '0.172.0' }, 30_000);
      expect((await page.agentOptions()).find((option) => option.value === 'Codex')?.text).toBe('Codex');
      await page.target.waitFor({ state: 'visible' });
      await page.installMethod.waitFor({ state: 'hidden' });

      // The card offers the agent within a minute.
      await page.cancel.click();
      await app.tray.activate();
      const card = await app.waitForWindow('card');
      await card.byId('tile:codex').waitFor({ state: 'visible', timeoutMs: 60_000 });
    });
  });

  test.describe('Claude installed natively', () => {
    test.use({ agents: ['claude'] });

    test('VER-40: Uninstall… asks first, then removes the install in a terminal; settings and sign-in stay', async ({
      app, hub, sandbox,
    }) => {
      const native = path.join(sandbox.home, '.local', 'bin', 'claude.exe');
      const versions = path.join(sandbox.home, '.local', 'share', 'claude');
      const page = await VersionsPage.open(app);
      await page.row(native).byId('path').click();
      await page.uninstallHelp.waitFor({ text: `Uninstalling the selected install removes: ${native}, ${versions}` });

      // Step 1: the question, and Cancel starts nothing.
      await page.uninstall.click();
      expect(await app.dialogs.waitFor()).toMatchObject({
        dialog: 'confirm',
        title: 'Uninstall Claude?',
        message: `Claude at ${native} is removed in a terminal. Its settings, sign-ins and sessions stay.`,
        buttons: ['Uninstall', 'Cancel'],
      });
      await app.dialogs.answer('Cancel');
      await new Promise((resolve) => setTimeout(resolve, 1_500));
      expect(terminalRequests(hub)).toHaveLength(0);

      // Step 2: Uninstall opens the terminal running the CLI's uninstall, which removes exactly the installer's files.
      await page.uninstall.click();
      await app.dialogs.waitFor();
      await app.dialogs.answer('Uninstall');
      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      expect(terminalRequests(hub)[0].arguments).toEqual(['uninstall', '--agent', 'claude', '--install', native]);
      await waitForLog(sandbox, 'app', `uninstall: claude Native ${native}`);
      await waitForLog(sandbox, 'cli', 'Agents tray: uninstalling Claude 2.1.0 (native installer)');
      await waitForLog(sandbox, 'cli', `Removed ${native}`);
      await waitForLog(sandbox, 'cli', `Removed ${versions}`);
      await waitForLog(sandbox, 'cli', `Done: Claude is no longer installed at ${native}.`);

      // Step 4: the page shows the agent missing again; its settings folder (status line included) stays.
      await page.notInstalled.waitFor({ state: 'visible', timeoutMs: 30_000 });
      expect((await page.agentOptions()).find((option) => option.value === 'Claude')?.text).toBe('Claude (not installed)');
      await page.installMethod.waitFor({ state: 'visible', match: { selectedValue: 'Native' } });
      expect(fs.existsSync(native)).toBe(false);
      expect(fs.existsSync(versions)).toBe(false);
      expect(fs.existsSync(path.join(sandbox.home, '.claude', 'settings.json'))).toBe(true);
    });
  });

  test.describe('nothing installed, WinGet present', () => {
    test.use({ tools: ['winget'] });

    test('VER-38, VER-40 with WinGet: the tray installs and removes a WinGet package through winget', async ({
      app, hub, sandbox,
    }) => {
      const winget = path.join(sandbox.localAppData, 'Microsoft', 'WindowsApps', 'winget.exe');
      const page = await VersionsPage.open(app);
      await page.chooseAgent('Antigravity');
      await page.installMethod.select('WinGet');
      await page.installHelp.waitFor({ text: `Opens a terminal running: ${winget} install --id Google.AntigravityCLI --exact` });
      await page.install.click();

      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      expect(terminalRequests(hub)[0].arguments).toEqual(['install', '--agent', 'antigravity', '--method', 'winget']);
      await waitForLog(sandbox, 'cli', `> ${winget} install --id Google.AntigravityCLI --exact`);
      await waitForLog(sandbox, 'cli', 'Done: Antigravity 1.5.18 at ', 60_000);
      // WinGet read its source, then downloaded the installer the manifest names.
      expect(netCalls(hub)).toEqual(expect.arrayContaining([
        'GET cdn.winget.microsoft.com/cache/packages/Google.AntigravityCLI/versionData.mszyml',
        'GET cdn.winget.microsoft.com/cache/manifests/g/Google/AntigravityCLI/1.5.18/Google.AntigravityCLI.merged.yaml',
        'GET storage.googleapis.com/antigravity-public/antigravity-cli/1.5.18-20261201.1/windows-x64/cli_windows_x64.exe',
      ]));

      const row = await page.waitForRow({ Method: 'WinGet', Version: '1.5.18' }, 30_000);
      await page.row(row.Executable).byId('path').click();
      await page.uninstallHelp.waitFor({
        text: `Uninstalling the selected install opens a terminal running: ${winget} uninstall --id Google.AntigravityCLI --exact`,
      });
      await page.uninstall.click();
      await app.dialogs.waitFor();
      await app.dialogs.answer('Uninstall');
      await expect.poll(() => terminalRequests(hub).length).toBe(2);
      expect(terminalRequests(hub)[1].arguments).toEqual(['uninstall', '--agent', 'antigravity', '--install', row.Executable]);
      await waitForLog(sandbox, 'cli', `> ${winget} uninstall --id Google.AntigravityCLI --exact`);
      await waitForLog(sandbox, 'cli', `Done: Antigravity is no longer installed at ${row.Executable}.`);
      await page.notInstalled.waitFor({ state: 'visible', timeoutMs: 30_000 });
    });
  });
});
