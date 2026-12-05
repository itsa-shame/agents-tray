import * as fs from 'node:fs';
import * as path from 'node:path';
import { agentVersion } from '../lib/db';
import { netCalls } from '../lib/expectNet';
import { expect, test } from '../lib/fixtures';
import {
  DOWNLOADS, exe, nativeClaude, npmExecutable, npmPackageFile, npmPrefix, npmShim, ownExecutable, runArguments,
} from '../lib/platform';
import { waitForLog } from '../lib/logs';
import { isWindows } from '../lib/paths';
import { terminalRequests, VersionsPage } from '../lib/versionsPage';

test.describe('Installations: the tray\'s install and switching', () => {

  test.describe('Claude installed natively and with npm', () => {
    test.use({ agents: ['claude', 'claude:npm'] });

    test('VER-05: the tray\'s install is drafted, saved on OK and used by new agents', async ({ app, hub, sandbox }) => {
      const native = nativeClaude(sandbox);
      const npmClaude = npmShim(sandbox, 'claude');
      const page = await VersionsPage.open(app);

      // Without a choice the tray runs the agent's own installer's install.
      await page.waitForRow({ Executable: native, IsTray: true });
      await page.waitForRow({ Executable: npmClaude, IsTray: false });

      // The radio drafts the choice; checking the saved one again clears the draft.
      await page.row(npmClaude).byId('tray').click();
      await page.waitForRow({ Executable: npmClaude, IsTray: true });
      expect((await page.rows()).filter((row) => row.IsTray)).toHaveLength(1);
      await page.apply.waitFor({ state: 'enabled' });
      await page.row(native).byId('tray').click();
      await page.waitForRow({ Executable: native, IsTray: true });
      await page.apply.waitFor({ state: 'disabled' });
      expect(agentVersion(sandbox, 'claude')?.install ?? null).toBeNull();

      await page.row(npmClaude).byId('tray').click();
      await page.apply.waitFor({ state: 'enabled' });
      await page.ok.click();
      await expect.poll(() => agentVersion(sandbox, 'claude')?.install).toBe(npmClaude);

      // A new agent runs from that install: npm's shim starts the package's own executable.
      await app.tray.activate();
      const card = await app.waitForWindow('card');
      await card.byId('card-new-agent').click();
      const claude = await hub.waitForAgent('claude');
      expect(path.resolve(claude.info.executable ?? '')).toBe(
        npmPackageFile(sandbox, '@anthropic-ai', 'claude-code', 'bin', exe('claude')));
      const [terminal] = terminalRequests(hub);
      expect(terminal.arguments).toEqual(runArguments(sandbox.home, '--account', 'main'));
      await claude.send({ type: 'exit' });
    });
  });

  test.describe('Codex installed with npm, one version behind', () => {
    test.use({ agents: ['codex:npm@0.171.0'] });

    test('VER-19: Switch… moves an npm install to another version and back in a terminal', async ({
      app, hub, sandbox,
    }) => {
      const shim = npmShim(sandbox, 'codex');
      const npm = npmExecutable(sandbox);
      const prefix = npmPrefix(sandbox);
      const page = await VersionsPage.open(app);
      await page.chooseAgent('Codex');
      await page.waitForRow({ Executable: shim, Method: 'npm', Version: '0.171.0' });

      await switchTo(page, shim, '0.172.0', npm, prefix);

      // The terminal ran the CLI's switch in the home folder, and the CLI ran npm against the registry.
      const terminals = terminalRequests(hub);
      expect(path.basename(terminals[0].program)).toBe(exe('agents-tray-cli'));
      expect(terminals[0].arguments).toEqual(['switch', '--agent', 'codex', '--install', shim, '--to', '0.172.0']);
      expect(path.resolve(terminals[0].folder)).toBe(path.resolve(sandbox.home));
      await waitForLog(sandbox, 'app', 'switch: codex Npm 0.171.0 -> 0.172.0');
      await waitForLog(sandbox, 'cli', 'Agents tray: Codex (npm) 0.171.0 -> 0.172.0');
      await waitForLog(sandbox, 'cli', `> ${npm} install --global --prefix ${prefix} @openai/codex@0.172.0`);
      await waitForLog(sandbox, 'cli', 'Done: Codex 0.172.0.');
      await waitForLog(sandbox, 'cli', 'Press Enter to close this window.');
      expect(netCalls(hub, 'registry.npmjs.org')).toContain(
        'GET registry.npmjs.org/@openai/codex/-/codex-0.172.0.tgz');

      // Step 3: back to the version it had.
      await switchTo(page, shim, '0.171.0', npm, prefix);
      await waitForLog(sandbox, 'cli', 'Done: Codex 0.171.0.');
    });
  });

  test.describe('the Antigravity CLI installed by its script', () => {
    test.use({ agents: ['agy'] });
    // Elsewhere the list holds only builds seen before (no winget-pkgs): a different setup, not yet in the harness.
    test.skip(!isWindows, 'Older Antigravity builds come from winget-pkgs on Windows only.');

    test('VER-21, VER-22: the tray swaps the binary for another build, keeps the old one, and goes back from it', async ({
      app, hub, sandbox,
    }) => {
      const agy = ownExecutable(sandbox, 'agy');
      const build = 'https://storage.googleapis.com/antigravity-public/antigravity-cli/1.5.12-20261201.1/windows-x64/cli_windows_x64.exe';
      const page = await VersionsPage.open(app);
      await page.chooseAgent('Antigravity');
      await page.row(agy).byId('path').click();
      await page.selectTarget('1.5.12');
      await page.switchHelp.waitFor({ state: 'visible', contains: `replaces ${agy}, keeping the old binary` });
      await page.switchButton.click();

      // VER-21: the build comes from winget-pkgs' manifest, checked by its sha256, and replaces the binary.
      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      expect(terminalRequests(hub)[0].arguments).toEqual(['switch', '--agent', 'antigravity', '--install', agy, '--to', '1.5.12']);
      await waitForLog(sandbox, 'cli', `> download ${build}`);
      await waitForLog(sandbox, 'cli', 'Sha256 checked.');
      await waitForLog(sandbox, 'cli', `Replacing ${agy}`);
      await waitForLog(sandbox, 'cli', 'Done: Antigravity 1.5.12.');
      await waitForLog(sandbox, 'cli',
        'Its updates are not frozen: it may update itself again. Freeze them on the tray\'s versions page.');
      expect(netCalls(hub)).toContain(
        'GET raw.githubusercontent.com/microsoft/winget-pkgs/master/manifests/g/Google/AntigravityCLI/1.5.12/Google.AntigravityCLI.installer.yaml');
      await page.waitForRow({ Executable: agy, Version: '1.5.12' }, 30_000);
      const versions = path.join(sandbox.dataDir, 'versions');
      expect(fs.existsSync(path.join(versions, 'antigravity', '1.5.18', 'agy.exe'))).toBe(true);
      expect(fs.existsSync(path.join(versions, 'staging')) ? fs.readdirSync(path.join(versions, 'staging')) : []).toEqual([]);
      await expect.poll(async () => (await page.options(page.target)).find((option) => option.value === '1.5.18')?.text)
        .toBe('1.5.18 (on disk)');

      // VER-22: back to the kept copy, without a download.
      const downloads = hub.net('storage.googleapis.com').length;
      await page.row(agy).byId('path').click();
      await page.selectTarget('1.5.18');
      await page.switchButton.click();
      await waitForLog(sandbox, 'cli', 'Using the copy of 1.5.18 kept by the tray.');
      await page.waitForRow({ Executable: agy, Version: '1.5.18' }, 30_000);
      expect(hub.net('storage.googleapis.com')).toHaveLength(downloads);
    });
  });

  test.describe('Claude installed natively', () => {
    test.use({ agents: ['claude'] });

    test('VER-12, VER-20: a native install moves to another version with claude install, its launcher replaced', async ({
      app, hub, sandbox,
    }) => {
      const native = nativeClaude(sandbox);
      const page = await VersionsPage.open(app);
      await page.row(native).byId('path').click();
      await page.selectTarget('2.0.8');
      await page.switchHelp.waitFor({ state: 'visible', text: `Opens a terminal running: ${native} install 2.0.8` });
      await page.switchButton.click();

      await expect.poll(() => terminalRequests(hub).length).toBe(1);
      await waitForLog(sandbox, 'cli', `> ${native} install 2.0.8`);
      await waitForLog(sandbox, 'cli', 'Done: Claude 2.0.8.');
      // The running launcher fetched the version from the release bucket, checked it, kept it and took its place.
      expect(netCalls(hub, 'downloads.claude.ai')).toEqual(expect.arrayContaining([
        'GET downloads.claude.ai/claude-code-releases/2.0.8/manifest.json',
        DOWNLOADS.claudeBuild('2.0.8'),
      ]));
      expect(fs.existsSync(path.join(sandbox.home, '.local', 'share', 'claude', 'versions', '2.0.8'))).toBe(true);
      await page.waitForRow({ Executable: native, Version: '2.0.8' }, 30_000);
      expect(agentVersion(sandbox, 'claude')?.pinned ?? null).toBeNull();
    });
  });
});

/** Selects the install, picks the version, reads the command the line names, clicks Switch… and waits for the table. */
async function switchTo(page: VersionsPage, executable: string, version: string, npm: string, prefix: string): Promise<void> {
  await page.row(executable).byId('path').click();
  await page.selectTarget(version);
  await page.switchHelp.waitFor({
    state: 'visible',
    text: `Opens a terminal running: ${npm} install --global --prefix ${prefix} @openai/codex@${version}`,
  });
  await page.switchButton.click();
  // The page scans again every few seconds while it is open.
  await page.waitForRow({ Executable: executable, Version: version }, 30_000);
}
