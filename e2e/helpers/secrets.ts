import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Sandbox } from '../services/sandbox/sandbox';

/**
 * The files of a sandbox that hold a secret (a setup login's password): the app's data folder (logs, the settings
 * database with its write-ahead log, the tray's SSH files), the stand-ins' logs, the person's `~/.ssh`, and what the fake
 * servers recorded (their calls and state). A fake server's scenario holds the password the test gave it and is left
 * out. Looked for as UTF-8 and as UTF-16 (the database and Windows' text may hold either).
 */
export function secretHolders(sandbox: Sandbox, secret: string): string[] {
  const needles = [Buffer.from(secret, 'utf8'), Buffer.from(secret, 'utf16le')];
  const servers = path.join(sandbox.root, 's');
  const recorded = fs.existsSync(servers)
    ? fs.readdirSync(servers).flatMap((server) => ['calls.jsonl', 'state.json'].map((name) => path.join(servers, server, name)))
    : [];
  return [sandbox.dataDir, path.join(sandbox.root, 'logs'), path.join(sandbox.home, '.ssh'), ...recorded]
    .flatMap(filesUnder)
    // A lock file holds nothing, and its owner keeps it closed to others (the backend's backend.lock).
    .filter((file) => !file.endsWith('.lock'))
    .filter((file) => {
      const bytes = fs.readFileSync(file);
      return needles.some((needle) => bytes.includes(needle));
    })
    .map((file) => path.relative(sandbox.root, file));
}

function filesUnder(place: string): string[] {
  if (!fs.existsSync(place)) return [];
  if (fs.statSync(place).isFile()) return [place];
  return fs.readdirSync(place, { withFileTypes: true }).flatMap((entry) => {
    const full = path.join(place, entry.name);
    if (entry.isDirectory()) return filesUnder(full);
    return entry.isFile() ? [full] : [];
  });
}
