import { spawnSync } from 'node:child_process';
import * as path from 'node:path';
import { appExecutable, requireFile } from './lib/paths';

/** Builds the test build once per run (skipped with E2E_SKIP_BUILD=1 or AGENTS_TRAY_E2E_APP) and checks it is there. */
export default async function globalSetup(): Promise<void> {
  if (!process.env.E2E_SKIP_BUILD && !process.env.AGENTS_TRAY_E2E_APP) {
    const result = spawnSync(process.execPath, [path.join(__dirname, 'scripts', 'build-app.mjs')], { stdio: 'inherit' });
    if (result.status !== 0) throw new Error(`Building the test build failed (exit ${result.status}).`);
  }

  requireFile(appExecutable(), 'Build it with `pnpm build:app` or point AGENTS_TRAY_E2E_APP at a test build.');
}
