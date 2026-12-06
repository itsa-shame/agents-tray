import * as path from 'node:path';
import { repoRoot, requireFile } from '../../helpers/paths';

/**
 * A client's test build: AGENTS_TRAY_E2E_APP when set (a published test build elsewhere), else the head's Debug
 * test-engine output (`bin/test-engine`, see Directory.Build.props) under the repository.
 */
export function testBuildExecutable(...headOutput: string[]): string {
  const override = process.env.AGENTS_TRAY_E2E_APP;
  return override ? path.resolve(override) : path.join(repoRoot, ...headOutput);
}

/** The agents-tray-cli a Debug build of the head copies beside the app (CopyCliNextToApp). */
export function cliBesideApp(executable: string, cliName: string): string {
  return requireFile(path.join(path.dirname(executable), cliName), 'The test build has no CLI beside it.');
}

/** A file scripts/build-app.mjs makes under tests/e2e/.build. */
export function harnessBuild(...parts: string[]): string {
  return requireFile(path.join(repoRoot, 'tests', 'e2e', '.build', ...parts), 'Build it with `pnpm build:app`.');
}
