import { createHash } from 'crypto';
import { BACKEND_SOCKET_NAME, PIPE_FOLDER, PIPE_HASH_BYTES, PIPE_NAME_PREFIX, OLD_DATA_FOLDER_NAME } from './constants';
import { pathFor } from './paths';

/**
 * Upper-cases one character at a time and keeps a character whose upper case is longer (`ß` stays `ß`), as .NET's
 * `ToUpperInvariant` does, so the pipe name matches the backend's for every path.
 */
function upperInvariant(text: string): string {
  return Array.from(text, (char) => {
    const upper = char.toUpperCase();
    return upper.length === char.length ? upper : char;
  }).join('');
}

/**
 * The Windows pipe name of the backend's instance folder: `AgentsToolkit-` and the first 8 bytes, lower-case hex, of the
 * SHA-256 of the folder's full path (UTF-8, no trailing separator, upper-cased); `NamedPipeTransport.NameFor`.
 * Resolving gives the full path with `\` separators and no trailing one (a drive's root keeps its own).
 */
export function pipeNameFor(instanceFolder: string): string {
  const full = pathFor('win32').resolve(instanceFolder);
  const hash = createHash('sha256').update(upperInvariant(full), 'utf8').digest();
  const paths = pathFor('win32');
  const inOld = upperInvariant(paths.basename(paths.dirname(full))) === upperInvariant(OLD_DATA_FOLDER_NAME);
  return (inOld ? `${OLD_DATA_FOLDER_NAME}-` : PIPE_NAME_PREFIX) + hash.subarray(0, PIPE_HASH_BYTES).toString('hex');
}

/**
 * Where the backend listens: the named pipe `\\.\pipe\AgentsToolkit-<hex>` on Windows, the Unix socket
 * `<instance folder>/backend.sock` elsewhere.
 */
export function endpointFor(instanceFolder: string, platform: NodeJS.Platform): string {
  return platform === 'win32'
    ? PIPE_FOLDER + pipeNameFor(instanceFolder)
    : pathFor(platform).join(instanceFolder, BACKEND_SOCKET_NAME);
}
