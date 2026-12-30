import { spawnSync } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import * as zlib from 'node:zlib';
import { copyExecutable } from '../../helpers/files';
import { isMac, isWindows, repoRoot, sandboxEmulatorExecutable } from '../../helpers/paths';

/** The sandbox's folders the remote tools go into. */
export interface RemoteFolders {
  readonly root: string;
  readonly bin: string;
  readonly dataDir: string;
}

const EXE = isWindows ? '.exe' : '';

/**
 * The OpenSSH programs the tray starts by absolute path (Core's SshExecutable: Windows' System32\OpenSSH first, else
 * /usr/bin), mapped in sandbox.json to the stand-ins in the sandbox's `bin`: a real ssh on this computer is never run.
 */
export function remotePrograms(bin: string): Record<string, string> {
  const folder = isWindows ? path.join(process.env.SystemRoot ?? 'C:\\Windows', 'System32', 'OpenSSH') : '/usr/bin';
  return Object.fromEntries(['ssh', 'ssh-keygen'].map((name) =>
    [isWindows ? `${folder}\\${name}${EXE}` : `${folder}/${name}`, path.join(bin, `${name}${EXE}`)]));
}

/** The folder of the server part's archives the backend sends (AGENTS_TOOLKIT_SERVER_PACKAGES). */
export function serverPackagesFolder(root: string): string {
  return path.join(root, 'server-packages');
}

/** This computer's git, for the sandbox's PATH on Windows (the system's sandbox PATH has none) and the fake servers. */
export function hostGit(): string {
  const found = spawnSync(isWindows ? 'where' : 'which', ['git'], { encoding: 'utf8' });
  const first = (found.stdout ?? '').split(/\r?\n/).find((line) => line.trim().length > 0)?.trim();
  if (!first) throw new Error('git is not on PATH: the folder mappings and the fake servers need it.');
  return first;
}

/**
 * What a sandbox with remote agents needs before the app starts: the ssh and ssh-keygen stand-ins in `bin` (mapped from
 * the system's paths), Mutagen's stand-in installed in the data folder as the tray's own installer leaves the pinned
 * build (so nothing is downloaded), and the server part's archives of this version (placeholders the fake servers check
 * by hash and layout).
 */
export function installRemoteTools(folders: RemoteFolders): void {
  for (const name of ['ssh', 'ssh-keygen']) copyExecutable(sandboxEmulatorExecutable(), path.join(folders.bin, `${name}${EXE}`));
  installMutagen(folders.dataDir);
  const packages = serverPackagesFolder(folders.root);
  fs.mkdirSync(packages, { recursive: true });
  for (const arch of ['x64', 'arm64']) {
    const name = `agents-toolkit-server-${productVersion()}-linux-${arch}`;
    fs.writeFileSync(path.join(packages, `${name}.tar.gz`), zlib.gzipSync(tar([
      { name: `${name}/agents-toolkit-cli`, text: '#!/bin/sh\n# made-up server part: the fake server runs this computer\'s build\n' },
      { name: `${name}/agents-toolkit-server`, text: '#!/bin/sh\n# made-up server part\n' },
    ])));
  }
}

/**
 * Mutagen's stand-in as the installed pinned build (Core's MutagenFiles: `<data>/mutagen/<version>/mutagen`, the agents'
 * bundle beside it, the marker holding the pinned archive's SHA-256 for this system), read from MutagenRelease.cs.
 */
function installMutagen(dataDir: string): void {
  const release = fs.readFileSync(path.join(repoRoot, 'backend', 'src', 'AgentsToolkit.Core', 'Services', 'FolderSync', 'Mutagen',
    'MutagenRelease.cs'), 'utf8');
  const version = /Version = "([^"]+)"/.exec(release)?.[1];
  const os = isWindows ? 'windows' : isMac ? 'darwin' : 'linux';
  const arch = process.arch === 'arm64' ? 'arm64' : 'amd64';
  const sha = new RegExp(`"mutagen_${os}_${arch}_v[^"]+", [0-9_]+,\\s*"([0-9a-f]{64})"`).exec(release)?.[1];
  if (!version || !sha) throw new Error('MutagenRelease.cs: no pinned archive for this system');

  const folder = path.join(dataDir, 'mutagen', version);
  copyExecutable(sandboxEmulatorExecutable(), path.join(folder, `mutagen${EXE}`));
  fs.writeFileSync(path.join(folder, 'mutagen-agents.tar.gz'), 'the stand-in installs no agent');
  fs.writeFileSync(path.join(folder, 'installed'), `${sha}\n`);
}

/** The product's version (common/Directory.Build.props): the archives' names carry it. */
function productVersion(): string {
  const props = fs.readFileSync(path.join(repoRoot, 'common', 'Directory.Build.props'), 'utf8');
  const version = /<Version>([^<]+)<\/Version>/.exec(props)?.[1];
  if (!version) throw new Error('common/Directory.Build.props has no <Version>');
  return version;
}

/** A ustar archive of plain files (0755, owner 0), as the fake servers read it. */
function tar(files: readonly { name: string; text: string }[]): Buffer {
  const blocks: Buffer[] = [];
  for (const file of files) {
    const body = Buffer.from(file.text);
    const header = Buffer.alloc(512);
    header.write(file.name, 0, 100, 'utf8');
    header.write('0000755\0', 100);
    header.write('0000000\0', 108);
    header.write('0000000\0', 116);
    header.write(`${body.length.toString(8).padStart(11, '0')}\0`, 124);
    header.write(`${Math.floor(Date.now() / 1000).toString(8).padStart(11, '0')}\0`, 136);
    header.write('        ', 148);
    header.write('0', 156);
    header.write('ustar\0' + '00', 257);
    const sum = header.reduce((total, byte) => total + byte, 0);
    header.write(`${sum.toString(8).padStart(6, '0')}\0 `, 148);
    blocks.push(header, body, Buffer.alloc((512 - (body.length % 512)) % 512));
  }
  blocks.push(Buffer.alloc(1024));
  return Buffer.concat(blocks);
}
