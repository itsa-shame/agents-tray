import * as assert from 'assert/strict';
import { createRevealer, RevealOptions } from '../../src/core/reveal';
import { FakeClock, FakeHost, FakeLogger, FakeTerminal, flushPromises } from './fakes';

const options: RevealOptions = { retryDelaysMs: [1000, 3000], windowMs: 30_000 };
const SPEC = { name: 'Claude', shellPath: '/opt/agents-toolkit/agents-toolkit-cli', shellArgs: ['run'], cwd: '/', isTransient: true } as const;

function setup() {
  const host = new FakeHost();
  const clock = new FakeClock();
  const logger = new FakeLogger();
  const revealer = createRevealer(host, clock, options, logger);
  const terminal = host.create(SPEC);
  return { host, clock, logger, revealer, terminal };
}

const showCount = (terminal: FakeTerminal): number => terminal.shows.length;

describe('createRevealer', () => {
  it('shows the new terminal at once, with focus', () => {
    const { revealer, terminal } = setup();
    revealer.reveal(terminal);
    assert.deepEqual(terminal.shows, [false]);
  });

  it('shows it again after each retry delay', () => {
    const { clock, revealer, terminal } = setup();
    revealer.reveal(terminal);
    clock.advance(1000);
    assert.equal(showCount(terminal), 2);
    clock.advance(2000);
    assert.equal(showCount(terminal), 3);
    assert.ok(terminal.shows.every((preserveFocus) => preserveFocus === false));
  });

  it('shows it again once when the window gets focus and once when the folder gets trusted', () => {
    const { host, revealer, terminal } = setup();
    revealer.reveal(terminal);
    host.windowFocused.fire();
    host.windowFocused.fire();
    host.trustGranted.fire();
    host.trustGranted.fire();
    assert.equal(showCount(terminal), 3);
  });

  it('shows it again once its process started', async () => {
    const { host, revealer, terminal } = setup();
    revealer.reveal(terminal);
    host.started.get(terminal)?.resolve(4242);
    await flushPromises();
    assert.equal(showCount(terminal), 2);
  });

  it('logs a process start that failed instead of throwing', async () => {
    const { host, logger, revealer, terminal } = setup();
    revealer.reveal(terminal);
    host.started.get(terminal)?.reject(new Error('gone'));
    await flushPromises();
    assert.equal(showCount(terminal), 1);
    assert.match(logger.lines.join('\n'), /did not report its start: gone/);
  });

  it('stops when the user picks another terminal after this one was active', () => {
    const { host, clock, revealer, terminal } = setup();
    const other = host.create({ ...SPEC, name: 'bash' });
    revealer.reveal(terminal);
    host.activeChanged.fire(terminal);
    host.activeChanged.fire(other);
    clock.advance(5000);
    host.windowFocused.fire();
    assert.equal(showCount(terminal), 1);
  });

  it('keeps going while another terminal is active but this one never was (the first show was lost)', () => {
    const { host, clock, revealer, terminal } = setup();
    const restored = host.create({ ...SPEC, name: 'restored' });
    revealer.reveal(terminal);
    host.activeChanged.fire(restored);
    clock.advance(1000);
    assert.equal(showCount(terminal), 2);
  });

  it('stops once the user typed into the terminal', () => {
    const { host, clock, revealer, terminal } = setup();
    revealer.reveal(terminal);
    host.interacted.fire(terminal);
    clock.advance(5000);
    assert.equal(showCount(terminal), 1);
  });

  it('stops when the terminal closed', () => {
    const { host, clock, revealer, terminal } = setup();
    revealer.reveal(terminal);
    host.close(terminal);
    clock.advance(5000);
    host.windowFocused.fire();
    assert.equal(showCount(terminal), 1);
  });

  it('stops after its window and releases every timer and listener', () => {
    const { host, clock, revealer, terminal } = setup();
    revealer.reveal(terminal);
    clock.advance(options.windowMs);
    host.windowFocused.fire();
    assert.equal(showCount(terminal), 3); // the first show and the two delays
    assert.equal(clock.pending, 0);
    assert.equal(host.windowFocused.count + host.trustGranted.count + host.activeChanged.count, 0);
  });

  it('stops every pending reveal when disposed', () => {
    const { host, clock, revealer, terminal } = setup();
    revealer.reveal(terminal);
    revealer.dispose();
    clock.advance(5000);
    host.windowFocused.fire();
    assert.equal(showCount(terminal), 1);
    assert.equal(clock.pending, 0);
  });
});
