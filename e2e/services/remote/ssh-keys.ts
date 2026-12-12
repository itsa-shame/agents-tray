import * as crypto from 'node:crypto';
import * as fs from 'node:fs';
import * as path from 'node:path';
import type { Sandbox } from '../sandbox/sandbox';

/** A key pair a person already has in `~/.ssh` (made-up bytes): its files and its public key's fingerprint. */
export interface UserKey {
  readonly privateFile: string;
  readonly publicFile: string;
  readonly fingerprint: string;
}

/**
 * An ed25519 key pair in the sandbox home's `~/.ssh` as ssh-keygen leaves one: the private file (a placeholder) and the
 * public line `ssh-ed25519 <blob> <comment>` with a well-formed blob of made-up bytes.
 */
export function writeUserKey(sandbox: Sandbox, name = 'id_ed25519', comment = 'user@example'): UserKey {
  const folder = path.join(sandbox.home, '.ssh');
  fs.mkdirSync(folder, { recursive: true });
  const type = Buffer.from('ssh-ed25519');
  const key = crypto.randomBytes(32);
  const blob = Buffer.concat([length(type.length), type, length(key.length), key]);
  const privateFile = path.join(folder, name);
  const publicFile = `${privateFile}.pub`;
  fs.writeFileSync(privateFile, '-----BEGIN OPENSSH PRIVATE KEY-----\nmade-up\n-----END OPENSSH PRIVATE KEY-----\n');
  fs.writeFileSync(publicFile, `ssh-ed25519 ${blob.toString('base64')} ${comment}\n`);
  const digest = crypto.createHash('sha256').update(blob).digest('base64').replace(/=+$/, '');
  return { privateFile, publicFile, fingerprint: `SHA256:${digest}` };
}

function length(value: number): Buffer {
  const bytes = Buffer.alloc(4);
  bytes.writeUInt32BE(value);
  return bytes;
}
