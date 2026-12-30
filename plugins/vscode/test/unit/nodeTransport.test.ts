// The socket transport over a real local channel: a named pipe on Windows, a Unix socket elsewhere.
import * as assert from 'assert/strict';
import * as crypto from 'crypto';
import * as fs from 'fs';
import * as net from 'net';
import * as os from 'os';
import * as path from 'path';
import { MessageTransport } from '../../src/core/rpc/transport';
import { connectNode } from '../../src/host/nodeTransport';

function endpoint(): { path: string; cleanup(): void } {
  const id = crypto.randomBytes(6).toString('hex');
  if (process.platform === 'win32') return { path: `\\\\.\\pipe\\agents-toolkit-launcher-unit-${id}`, cleanup: () => undefined };
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'atl-'));
  return { path: path.join(folder, 's.sock'), cleanup: () => fs.rmSync(folder, { recursive: true, force: true }) };
}

function nextLines(transport: MessageTransport, count: number): Promise<string[]> {
  const got: string[] = [];
  return new Promise((resolve) => {
    const subscription = transport.onLine((line) => {
      got.push(line);
      if (got.length === count) {
        subscription.dispose();
        resolve(got);
      }
    });
  });
}

describe('connectNode (a real local socket)', () => {
  let server: net.Server;
  let place: { path: string; cleanup(): void };
  let accepted: Promise<net.Socket>;

  beforeEach(async () => {
    place = endpoint();
    server = net.createServer();
    accepted = new Promise((resolve) => server.once('connection', resolve));
    await new Promise<void>((resolve) => server.listen(place.path, resolve));
  });

  afterEach(async () => {
    await new Promise<void>((resolve) => server.close(() => resolve()));
    place.cleanup();
  });

  it('reads lines written in pieces, merged, and with \\r\\n', async () => {
    const transport = await connectNode(place.path);
    const socket = await accepted;
    const lines = nextLines(transport, 3);

    socket.write('{"a":');
    await new Promise((resolve) => setTimeout(resolve, 20));
    socket.write('1}\n{"b":2}\r\n{"c":"ü');
    await new Promise((resolve) => setTimeout(resolve, 20));
    socket.write('"}\n');

    assert.deepEqual(await lines, ['{"a":1}', '{"b":2}', '{"c":"ü"}']);
    transport.close();
  });

  it('writes lines the other end reads, and reports the other end closing', async () => {
    const transport = await connectNode(place.path);
    const socket = await accepted;
    const received = new Promise<string>((resolve) => socket.once('data', (data) => resolve(data.toString('utf8'))));
    await transport.send('{"jsonrpc":"2.0","method":"ide.folders","params":{"folders":[]}}\n');
    assert.equal(await received, '{"jsonrpc":"2.0","method":"ide.folders","params":{"folders":[]}}\n');

    const closed = new Promise<void>((resolve) => transport.onClose(() => resolve()));
    socket.destroy();
    await closed;
    await assert.rejects(transport.send('{}\n'));
  });

  it('fails to connect when nothing listens', async () => {
    await assert.rejects(connectNode(endpoint().path));
  });
});
