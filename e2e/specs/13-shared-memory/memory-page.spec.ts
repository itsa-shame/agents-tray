import * as fs from 'node:fs';
import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { querySettings } from '../../helpers/db';
import { CLIENT } from '../../services/clients';
import { memoryConfigFile, memoryFolder } from '../../services/memory/memory-tools';
import type { Sandbox } from '../../services/sandbox/sandbox';

const SLOW = { timeoutMs: 30_000 } as const;

/** general_settings.shared_memory: 1 while shared memory is enabled. */
function savedSharedMemory(sandbox: Sandbox): number | null {
  return querySettings<{ shared_memory: number }>(sandbox, 'select gs.shared_memory from general_settings gs')[0]
    ?.shared_memory ?? null;
}

test.describe('Shared memory: the Memory page', () => {
  test.skip(!CLIENT.settingsPages.includes('Memory'), 'this client has no Memory page yet');

  test('MEM-01 · off at first: the switch unticked, the store not downloaded, nothing on disk', cases('MEM-01'),
    async ({ sandbox, settings }) => {
      await settings.open('Memory');
      const page = settings.memory;

      await page.state.waitFor({ text: 'off' });
      expect((await page.enable.query())?.isChecked).toBe(false);
      expect((await page.version.query())?.text).toMatch(/^\d+\.\d+\.\d+ \(downloaded when shared memory is turned on\)$/);
      expect((await page.data.query())?.text).toContain(memoryFolder(sandbox.dataDir));
      expect((await page.address.query())?.visible ?? false).toBe(false);
      expect(fs.existsSync(memoryFolder(sandbox.dataDir))).toBe(false);
    });

  test.describe('with the store there', () => {
    test.use({ memoryStore: true });

    test('MEM-02 · turning it on starts the store with the tray\'s configuration; turning it off stops it',
      cases('MEM-02'), async ({ sandbox, settings }) => {
        await settings.open('Memory');
        const page = settings.memory;
        await page.state.waitFor({ text: 'off' });

        await test.step('ticked: the store runs on a loopback address, the setting is saved, Apply stays greyed out', async () => {
          await page.enable.click();
          await page.state.waitFor({ text: 'running', ...SLOW });

          expect((await page.enable.query())?.isChecked).toBe(true);
          expect((await page.version.query())?.text).toMatch(/^\d+\.\d+\.\d+$/);
          const address = (await page.address.query())?.text ?? '';
          expect(address).toMatch(/^http:\/\/127\.0\.0\.1:\d+$/);
          expect((await fetch(`${address}/healthz`)).status).toBe(200);
          expect(savedSharedMemory(sandbox)).toBe(1);
          expect((await settings.apply.query())?.enabled).toBe(false);

          const config = fs.readFileSync(memoryConfigFile(sandbox.dataDir), 'utf8');
          expect(config).toContain(`bind = "${address.replace('http://', '')}"`);
          expect(config).toContain('embedding_provider = "none"');
          expect(config).toContain('backfill_on_start = false');
        });

        await test.step('the buttons are in one row above the facts, in sight without scrolling', async () => {
          const buttons = [settings.window.byId('memory-browse'), page.importFind, page.clean];
          const bounds = await Promise.all(buttons.map(async (button) => (await button.query())?.bounds));
          const state = (await page.state.query())?.bounds;
          expect(new Set(bounds.map((box) => Math.round(box?.y ?? -1))).size).toBe(1);
          expect((bounds[0]?.y ?? 0) + (bounds[0]?.height ?? 0)).toBeLessThanOrEqual(state?.y ?? 0);
        });

        await test.step('unticked: the store stops, its data stays', async () => {
          const address = (await page.address.query())?.text ?? '';
          await page.enable.click();
          await page.state.waitFor({ text: 'off', ...SLOW });

          expect((await page.enable.query())?.isChecked).toBe(false);
          expect(savedSharedMemory(sandbox)).toBe(0);
          await expect.poll(() => fetch(`${address}/healthz`).then(() => 'answers', () => 'gone')).toBe('gone');
          expect(fs.existsSync(memoryConfigFile(sandbox.dataDir))).toBe(true);
        });
      });
  });

  test('MEM-03 · a download that fails is told on the page, with Try again', cases('MEM-03'), async ({ settings }) => {
    await settings.open('Memory');
    const page = settings.memory;
    await page.state.waitFor({ text: 'off' });

    await page.enable.click();
    await page.state.waitFor({ text: 'not running', ...SLOW });

    expect((await page.enable.query())?.isChecked).toBe(true);
    expect((await page.error.query())?.text)
      .toContain('The download failed; what came is kept, and the next try goes on from there.');
    expect((await page.retry.query())?.visible).toBe(true);

    // Try again is away while the try is on its way; it comes back with the failure.
    await page.retry.click();
    await page.retry.waitFor({ state: 'visible', ...SLOW });
    await page.state.waitFor({ text: 'not running', ...SLOW });
  });
});
