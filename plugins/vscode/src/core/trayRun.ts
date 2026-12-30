import { CLI_NAMES, CLI_RUN_VERB } from './constants';
import { pathFor } from './paths';

/**
 * Whether a command is the tray's own CLI with `run`: an absolute path to `agents-toolkit-cli` (or `.exe`), then `run`.
 * `ide.open` cannot make the window run anything else.
 */
export function isTrayRun(command: readonly string[], platform: NodeJS.Platform): boolean {
  const [program, verb] = command;
  if (program === undefined || verb !== CLI_RUN_VERB) return false;

  const paths = pathFor(platform);
  return paths.isAbsolute(program) && CLI_NAMES.has(paths.basename(program).toLowerCase());
}
