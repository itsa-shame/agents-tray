import { OpenReason, OpenReasons } from '../constants';
import { describeError } from '../errors';
import { ownsFolder } from '../paths';
import { LaunchRegistry } from '../registry';
import { TerminalHandle } from '../terminal';
import { isTrayRun } from '../trayRun';
import { OpenParams, parseOpenParams } from './params';

/** `ide.open`'s result. */
export type OpenResult =
  | { readonly opened: true }
  | { readonly opened: false; readonly reason: OpenReason; readonly message: string };

export interface OpenContext<T extends TerminalHandle> {
  readonly platform: NodeJS.Platform;
  readonly launches: LaunchRegistry<T>;
  /** This window's workspace folders (file system paths). */
  folders(): readonly string[];
  /** Opens, registers and shows the launch's terminal; throws when VS Code cannot. */
  start(open: OpenParams): T;
}

function notOpened(reason: OpenReason, message: string): OpenResult {
  return { opened: false, reason, message };
}

/**
 * Handles `ide.open`: the folder must be one of this window's and the command the tray's CLI with `run`; then the tab
 * opens (or, for a launch already open here, is shown again).
 */
export function openLaunch<T extends TerminalHandle>(params: unknown, context: OpenContext<T>): OpenResult {
  const parsed = parseOpenParams(params);
  if (!parsed.ok) return notOpened(OpenReasons.refused, `The request was refused: ${parsed.reason}.`);

  const open = parsed.value;
  if (!ownsFolder(context.folders(), open.folder, context.platform)) {
    return notOpened(OpenReasons.folderNotOpen, `${open.folder} is not open in this window.`);
  }
  if (!isTrayRun(open.command, context.platform)) {
    return notOpened(OpenReasons.refused, "The request was refused: its command is not the tray's CLI with run.");
  }

  const existing = context.launches.terminalOf(open.launch);
  if (existing !== undefined) {
    existing.show(false);
    return { opened: true };
  }

  try {
    context.start(open);
    return { opened: true };
  } catch (error) {
    return notOpened(OpenReasons.failed, `The terminal did not open: ${describeError(error)}`);
  }
}
