import * as assert from 'assert/strict';
import { encodeLine, LineDecoder, LineTooLongError } from '../../src/core/rpc/framing';

const bytes = (text: string): Buffer => Buffer.from(text, 'utf8');

describe('LineDecoder', () => {
  it('returns each line ended by \\n, without the line end', () => {
    const decoder = new LineDecoder(1024);
    assert.deepEqual(decoder.push(bytes('{"a":1}\n')), ['{"a":1}']);
  });

  it('keeps a line split across reads until its end arrives', () => {
    const decoder = new LineDecoder(1024);
    assert.deepEqual(decoder.push(bytes('{"jsonrpc":"2.0",')), []);
    assert.deepEqual(decoder.push(bytes('"id":1')), []);
    assert.deepEqual(decoder.push(bytes(',"result":null}\n')), ['{"jsonrpc":"2.0","id":1,"result":null}']);
  });

  it('splits several lines merged into one read, and keeps the unfinished rest', () => {
    const decoder = new LineDecoder(1024);
    assert.deepEqual(decoder.push(bytes('one\ntwo\nthr')), ['one', 'two']);
    assert.deepEqual(decoder.push(bytes('ee\n')), ['three']);
  });

  it('drops a \\r before the \\n, also when they arrive in different reads', () => {
    const decoder = new LineDecoder(1024);
    assert.deepEqual(decoder.push(bytes('one\r\ntwo\r')), ['one']);
    assert.deepEqual(decoder.push(bytes('\n')), ['two']);
  });

  it('keeps a \\r inside a line', () => {
    assert.deepEqual(new LineDecoder(1024).push(bytes('a\rb\n')), ['a\rb']);
  });

  it('decodes a UTF-8 character split across reads whole', () => {
    const decoder = new LineDecoder(1024);
    const text = bytes('"Grüße, 世界"\n');
    const cut = text.indexOf(0xbc); // the second byte of ü
    assert.deepEqual(decoder.push(text.subarray(0, cut)), []);
    assert.deepEqual(decoder.push(text.subarray(cut)), ['"Grüße, 世界"']);
  });

  it('skips empty lines', () => {
    assert.deepEqual(new LineDecoder(1024).push(bytes('\n\r\none\n\n')), ['one']);
  });

  it('refuses a line longer than the limit, finished or not', () => {
    assert.throws(() => new LineDecoder(4).push(bytes('12345\n')), LineTooLongError);
    assert.throws(() => new LineDecoder(4).push(bytes('12345')), LineTooLongError);
    assert.deepEqual(new LineDecoder(4).push(bytes('1234\n')), ['1234']);
  });
});

describe('encodeLine', () => {
  it('writes one JSON line ending in \\n, escaping line breaks inside strings', () => {
    assert.equal(encodeLine({ text: 'a\nb' }), '{"text":"a\\nb"}\n');
  });
});
