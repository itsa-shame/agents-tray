import * as path from 'path';

/** The path rules of an OS, so the rules of every OS can be tested on any host. */
export function pathFor(platform: NodeJS.Platform): path.PlatformPath {
  return platform === 'win32' ? path.win32 : path.posix;
}

/** Windows and macOS file systems ignore case (by default). */
function ignoresCase(platform: NodeJS.Platform): boolean {
  return platform === 'win32' || platform === 'darwin';
}

function normalize(value: string, platform: NodeJS.Platform): string {
  const resolved = pathFor(platform).resolve(value).replace(/[\\/]+$/, '');
  return ignoresCase(platform) ? resolved.toLowerCase() : resolved;
}

/** Whether two paths name one folder: resolved, trailing separators aside, case aside on Windows and macOS. */
export function samePath(a: string, b: string, platform: NodeJS.Platform): boolean {
  return normalize(a, platform) === normalize(b, platform);
}

/** Whether `folder` is one of this window's workspace folders (their file system paths). */
export function ownsFolder(workspaceFolders: readonly string[], folder: string, platform: NodeJS.Platform): boolean {
  return workspaceFolders.some((owned) => samePath(owned, folder, platform));
}
