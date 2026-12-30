import * as path from 'node:path';
import { repoRoot, requireFile } from '../../helpers/paths';

/**
 * A client's test build: AGENTS_TOOLKIT_E2E_APP when set (a published test build elsewhere), else its place under the
 * repository: a MAUI head's Debug test-engine output (`bin/test-engine`, see common/Directory.Build.props), the Linux
 * client's folder scripts/build-app.mjs stages (`e2e/.build/linux-app`).
 */
export function testBuildExecutable(...headOutput: string[]): string {
  const override = process.env.AGENTS_TOOLKIT_E2E_APP;
  return override ? path.resolve(override) : path.join(repoRoot, ...headOutput);
}

/** The agents-toolkit-cli beside the app: a MAUI head's Debug build copies it (CopyCliNextToApp), build-app.mjs publishes
 * it into the Linux client's folder. */
export function cliBesideApp(executable: string, cliName: string): string {
  return requireFile(path.join(path.dirname(executable), cliName), 'The test build has no CLI beside it.');
}

/** A file scripts/build-app.mjs makes under e2e/.build. */
export function harnessBuild(...parts: string[]): string {
  return requireFile(path.join(repoRoot, 'e2e', '.build', ...parts), 'Build it with `pnpm build:app`.');
}
