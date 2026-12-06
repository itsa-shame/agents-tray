import * as path from 'node:path';
import { copyExecutable } from '../../helpers/files';
import { sandboxEmulatorExecutable } from '../../helpers/paths';
import { CLIENT } from '../clients';
import type { Sandbox } from './sandbox';

/**
 * The OS programs the client drives (its terminal, its key store; `CLIENT.shellTools`), as copies of the sandbox
 * emulator in the sandbox's `bin`: first on PATH, and those the client starts by absolute path mapped to them in
 * sandbox.json. Returns the files.
 */
export function installShellTools(sandbox: Sandbox): string[] {
  return CLIENT.shellTools.names.map((name) =>
    copyExecutable(sandboxEmulatorExecutable(), path.join(sandbox.bin, name)));
}
