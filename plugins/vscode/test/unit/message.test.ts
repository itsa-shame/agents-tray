import * as assert from 'assert/strict';
import { classify, errorMessage, resultMessage } from '../../src/core/rpc/message';
import { RpcCodes } from '../../src/core/rpc/rpcError';

describe('classify', () => {
  it('reads a request, a notification, a result and an error answer', () => {
    assert.deepEqual(classify('{"jsonrpc":"2.0","id":3,"method":"ide.open","params":{"a":1}}'),
      { kind: 'request', id: 3, method: 'ide.open', params: { a: 1 } });
    assert.deepEqual(classify('{"jsonrpc":"2.0","method":"ide.folders","params":{"folders":[]}}'),
      { kind: 'notification', method: 'ide.folders', params: { folders: [] } });
    assert.deepEqual(classify('{"jsonrpc":"2.0","id":1,"result":null}'), { kind: 'result', id: 1, result: null });
    assert.deepEqual(classify('{"jsonrpc":"2.0","id":1,"error":{"code":-32000,"message":"no","data":{"kind":"x"}}}'),
      { kind: 'error', id: 1, error: { code: -32000, message: 'no', data: { kind: 'x' } } });
  });

  it('calls a line that is not JSON a parse error, and other shapes invalid requests', () => {
    assert.equal((classify('{oops') as { code: number }).code, RpcCodes.parseError);
    assert.equal((classify('[1]') as { code: number }).code, RpcCodes.invalidRequest);
    assert.equal((classify('{"jsonrpc":"2.0","id":2}') as { code: number }).code, RpcCodes.invalidRequest);
    assert.equal((classify('{"jsonrpc":"2.0","id":null,"method":"x"}') as { code: number }).code,
      RpcCodes.invalidRequest);
  });

  it('builds answers with a null result for a handler that returned nothing', () => {
    assert.deepEqual(resultMessage(4, undefined), { jsonrpc: '2.0', id: 4, result: null });
    assert.deepEqual(errorMessage(null, { code: -32700, message: 'bad' }),
      { jsonrpc: '2.0', id: null, error: { code: -32700, message: 'bad' } });
  });
});
