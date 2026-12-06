import { defineConfig } from '@playwright/test';
import * as path from 'node:path';

const e2eRoot = __dirname;

/**
 * One app at a time: every test starts its own test build in its own sandbox, but the tray icon, the windows and the
 * desktop's focus are shared, so tests run one after another.
 *
 * Specs follow the manual plans' areas (specs/NN-<area>/ for docs/testing/<os>/NN-<area>.md; specs/harness for the
 * harness's own tests). Each test carries its cases' tags (helpers/cases.ts): `--grep @P1` runs the smoke cases,
 * `--grep @SES-09` one case, `--grep-invert @harness` leaves the harness's own tests out.
 */
export default defineConfig({
  testDir: path.join(e2eRoot, 'specs'),
  fullyParallel: false,
  workers: 1,
  retries: 0,
  timeout: 90_000,
  expect: { timeout: 10_000 },
  reporter: [
    ['list'],
    ['html', { outputFolder: path.join(e2eRoot, 'playwright-report'), open: 'never' }],
  ],
  outputDir: path.join(e2eRoot, 'test-results'),
  globalSetup: require.resolve('./setup/global-setup.ts'),
});
