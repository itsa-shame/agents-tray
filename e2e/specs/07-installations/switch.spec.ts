import * as fs from 'node:fs';
import * as path from 'node:path';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { agentVersion } from '../../helpers/db';
import { waitForLog } from '../../helpers/logs';
import { netCalls } from '../../helpers/net';
import { isWindows } from '../../helpers/paths';
import { claudeVersionsFolder, DOWNLOADS, exe, nativeClaude, npmExecutable, npmPrefix, npmShim, ownExecutable } from '../../helpers/platform';
import type { InstallationsPage } from '../../pages/settings/installations-page';
import type { Sandbox } from '../../services/sandbox/sandbox';

/** The page scans again every few seconds while it is open: a switched install shows its version within this. */
const RESCAN_TIMEOUT_MS = 30_000;

/** npm's switch of Codex to a version, run from the page; waits until the table shows it. */
async function switchCodexWithNpm(page: InstallationsPage, sandbox: Sandbox, version: string): Promise<void> {
  const shim = npmShim(sandbox, 'codex');
  await page.startSwitch(shim, version, {
    text: `Opens a terminal running: ${npmExecutable(sandbox)} install --global --prefix ${npmPrefix(sandbox)} @openai/codex@${version}`,
  });
  await page.waitForRow({ Executable: shim, Version: version }, RESCAN_TIMEOUT_MS);
}

test.describe('Installations: switching versions', () => {

  test.describe('Codex installed with npm, one version behind', () => {
    test.use({ agents: ['codex:npm@0.171.0'] });

    test('VER-19 · Switch… moves an npm install to another version and back in a terminal', cases('VER-19'), async ({
      hub, installations: page, sandbox,
    }) => {
      const shim = npmShim(sandbox, 'codex');
      const npm = npmExecutable(sandbox);
      await page.open();
      await page.chooseAgent('Codex');
      await page.waitForRow({ Executable: shim, Method: 'npm', Version: '0.171.0' });

      await test.step('Steps 1-2: to the newer version: the terminal runs the CLI\'s switch, which runs npm', async () => {
        await switchCodexWithNpm(page, sandbox, '0.172.0');
        const [terminal] = hub.terminalRequests();
        expect(path.basename(terminal.program)).toBe(exe('agents-toolkit-cli'));
        expect(terminal.arguments).toEqual(['switch', '--agent', 'codex', '--install', shim, '--to', '0.172.0']);
        expect(path.resolve(terminal.folder)).toBe(path.resolve(sandbox.home));
        await waitForLog(sandbox, 'backend', 'switch: codex Npm 0.171.0 -> 0.172.0');
        await waitForLog(sandbox, 'cli', 'Agents Toolkit: Codex (npm) 0.171.0 -> 0.172.0');
        await waitForLog(sandbox, 'cli', `> ${npm} install --global --prefix ${npmPrefix(sandbox)} @openai/codex@0.172.0`);
        await waitForLog(sandbox, 'cli', 'Done: Codex 0.172.0.');
        await waitForLog(sandbox, 'cli', 'Press Enter to close this window.');
        expect(netCalls(hub, 'registry.npmjs.org')).toContain('GET registry.npmjs.org/@openai/codex/-/codex-0.172.0.tgz');
      });

      await test.step('Step 3: back to the version it had', async () => {
        await switchCodexWithNpm(page, sandbox, '0.171.0');
        await waitForLog(sandbox, 'cli', 'Done: Codex 0.171.0.');
      });
    });
  });

  test.describe('the Antigravity CLI installed by its script', () => {
    test.use({ agents: ['agy'] });
    // Elsewhere the list holds only builds seen before (no winget-pkgs): a different setup, not yet in the harness.
    test.skip(!isWindows, 'Older Antigravity builds come from winget-pkgs on Windows only.');

    test('VER-21 · the tray swaps the binary for another build, keeps the old one, and goes back from it',
      cases('VER-21', 'VER-22'), async ({ hub, installations: page, sandbox }) => {
        const agy = ownExecutable(sandbox, 'agy');
        const build = 'https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.12-20261201.1/windows-x64/cli_windows_x64.exe';
        const versions = path.join(sandbox.dataDir, 'versions');
        await page.open();
        await page.chooseAgent('Antigravity');

        await test.step('VER-21: the build comes from winget-pkgs\' manifest, checked, and replaces the binary', async () => {
          await page.startSwitch(agy, '1.5.12', { contains: `replaces ${agy}, keeping the old binary` });
          await expect.poll(() => hub.terminalRequests().length).toBe(1);
          expect(hub.terminalRequests()[0].arguments)
            .toEqual(['switch', '--agent', 'antigravity', '--install', agy, '--to', '1.5.12']);
          await waitForLog(sandbox, 'cli', `> download ${build}`);
          await waitForLog(sandbox, 'cli', 'Sha256 checked.');
          await waitForLog(sandbox, 'cli', `Replacing ${agy}`);
          await waitForLog(sandbox, 'cli', 'Done: Antigravity 1.5.12.');
          await waitForLog(sandbox, 'cli',
            'Its updates are not frozen: it may update itself again. Freeze them on the tray\'s versions page.');
          expect(netCalls(hub)).toContain(
            'GET raw.githubusercontent.com/microsoft/winget-pkgs/master/manifests/g/Google/AntigravityCLI/1.5.12/Google.AntigravityCLI.installer.yaml');
          await page.waitForRow({ Executable: agy, Version: '1.5.12' }, RESCAN_TIMEOUT_MS);
          await page.sheetDone.waitFor({ text: 'Antigravity is at 1.5.12 now.', timeoutMs: RESCAN_TIMEOUT_MS });
          expect(fs.existsSync(path.join(versions, 'antigravity', '1.5.18', 'agy.exe'))).toBe(true);
          expect(fs.existsSync(path.join(versions, 'staging')) ? fs.readdirSync(path.join(versions, 'staging')) : []).toEqual([]);
          await page.closeSheet();
          await page.selectRow(agy);
          await page.openSwitch();
          await expect.poll(async () => (await page.options(page.target)).find((option) => option.value === '1.5.18')?.text)
            .toBe('1.5.18 (on disk)');
        });

        await test.step('VER-22: back to the kept copy, without a download', async () => {
          const downloads = hub.net('storage.googleapis.com').length;
          await page.selectTarget('1.5.18');
          await page.switchRun.click();
          await waitForLog(sandbox, 'cli', 'Using the copy of 1.5.18 kept by the tray.');
          await page.waitForRow({ Executable: agy, Version: '1.5.18' }, RESCAN_TIMEOUT_MS);
          expect(hub.net('storage.googleapis.com')).toHaveLength(downloads);
        });
      });
  });

  test.describe('Claude installed natively', () => {
    test.use({ agents: ['claude'] });

    test('VER-12 · a native install moves to another version with claude install, its launcher replaced',
      cases('VER-12', 'VER-20'), async ({ hub, installations: page, sandbox }) => {
        const native = nativeClaude(sandbox);
        await page.open();
        await page.startSwitch(native, '2.0.8', { text: `Opens a terminal running: ${native} install 2.0.8` });

        await expect.poll(() => hub.terminalRequests().length).toBe(1);
        await waitForLog(sandbox, 'cli', `> ${native} install 2.0.8`);
        await waitForLog(sandbox, 'cli', 'Done: Claude 2.0.8.');
        // The running launcher fetched the version from the release bucket, checked it, kept it and took its place.
        expect(netCalls(hub, 'downloads.claude.ai')).toEqual(expect.arrayContaining([
          'GET downloads.claude.ai/claude-code-releases/2.0.8/manifest.json',
          DOWNLOADS.claudeBuild('2.0.8'),
        ]));
        expect(fs.existsSync(path.join(claudeVersionsFolder(sandbox), 'versions', '2.0.8'))).toBe(true);
        await page.waitForRow({ Executable: native, Version: '2.0.8' }, RESCAN_TIMEOUT_MS);
        expect(agentVersion(sandbox, 'claude')?.pinned ?? null).toBeNull();
      });
  });
});
