import * as assert from 'assert/strict';
import { LaunchRegistry } from '../../src/core/registry';

describe('LaunchRegistry', () => {
  it('knows a launch and gives its terminal while its tab is open', () => {
    const launches = new LaunchRegistry<string>();
    launches.add('a', 'one');
    assert.equal(launches.terminalOf('a'), 'one');
    assert.ok(launches.knows('a'));
    assert.equal(launches.knows('b'), false);
  });

  it('forgets a closed terminal and says which launches it ran', () => {
    const launches = new LaunchRegistry<string>();
    launches.add('a', 'one');
    launches.add('b', 'two');
    assert.deepEqual(launches.remove('one'), ['a']);
    assert.deepEqual(launches.remove('one'), []);
    assert.deepEqual(launches.ids(), ['b']);
  });
});
