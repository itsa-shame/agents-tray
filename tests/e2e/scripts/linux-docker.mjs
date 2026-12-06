// Runs the end-to-end tests in a Linux container from any OS with Docker: builds the image (tests/e2e/docker/linux),
// keeps one container with the NuGet and pnpm caches in volumes, copies the working tree's files in (tracked and new,
// as git lists them; build output and node_modules stay in the container), builds the test build there and runs
// Playwright under Xvfb in a D-Bus session. The results come back to tests/e2e/test-results-linux.
//   node scripts/linux-docker.mjs [playwright arguments…]     e.g. specs/05-sessions --grep @SES-01
//   node scripts/linux-docker.mjs --shell                      a shell in the container instead
import { spawnSync } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..', '..');
const image = 'agents-tray-e2e-linux';
const container = 'agents-tray-e2e-linux';
const workdir = '/home/tester/agents-tray';
const results = path.join(repoRoot, 'tests', 'e2e', 'test-results-linux');
const args = process.argv.slice(2);

function run(command, commandArgs, options = {}) {
  console.log(`[linux-docker] ${command} ${commandArgs.join(' ')}`);
  const result = spawnSync(command, commandArgs, { cwd: repoRoot, stdio: 'inherit', ...options });
  if (result.error) throw result.error;
  return result.status ?? 1;
}

function must(command, commandArgs, options) {
  const status = run(command, commandArgs, options);
  if (status !== 0) process.exit(status);
}

/** A container's or an image's field (both are named alike here, so the type is always given). */
function inspect(type, target, format) {
  const result = spawnSync('docker', ['inspect', '--type', type, '--format', format, target], { encoding: 'utf8' });
  return result.status === 0 ? result.stdout.trim() : null;
}

/** running / stopped / missing; a container of an older image counts as missing (it is removed). */
function containerState() {
  const containerImage = inspect('container', container, '{{.Image}}');
  if (containerImage === null) return 'missing';
  if (containerImage !== inspect('image', image, '{{.Id}}')) {
    must('docker', ['rm', '-f', container]);
    return 'missing';
  }
  return inspect('container', container, '{{.State.Running}}') === 'true' ? 'running' : 'stopped';
}

/** The working tree's files as git lists them (tracked, and new ones not ignored), NUL-separated. */
function workingTreeFiles() {
  const result = spawnSync('git', ['ls-files', '-z', '--cached', '--others', '--exclude-standard'],
    { cwd: repoRoot, encoding: 'buffer', maxBuffer: 64 * 1024 * 1024 });
  if (result.status !== 0) throw new Error('git ls-files failed');
  const names = result.stdout.toString('utf8').split('\0').filter((name) => name && fs.existsSync(path.join(repoRoot, name)));
  return Buffer.from(names.join('\0') + '\0', 'utf8');
}

/** Replaces the container's copy of the sources (not its bin/obj, .build and node_modules) with the working tree. */
function syncSources() {
  must('docker', ['exec', container, 'bash', '-c',
    `mkdir -p ${workdir} && cd ${workdir} && find . -type f -not -path '*/bin/*' -not -path '*/obj/*' ` +
    `-not -path '*/node_modules/*' -not -path '*/.build/*' -not -path '*/test-results/*' -delete`]);
  const tar = spawnSync('tar', ['-c', '-f', '-', '--null', '-T', '-'],
    { cwd: repoRoot, input: workingTreeFiles(), maxBuffer: 1024 * 1024 * 1024 });
  if (tar.status !== 0) throw new Error(`tar failed: ${tar.stderr?.toString()}`);
  const extract = spawnSync('docker', ['exec', '-i', container, 'tar', '-x', '-f', '-', '-C', workdir],
    { input: tar.stdout, stdio: ['pipe', 'inherit', 'inherit'], maxBuffer: 1024 * 1024 * 1024 });
  if (extract.status !== 0) process.exit(extract.status ?? 1);
}

must('docker', ['build', '-t', image, 'tests/e2e/docker/linux']);
const state = containerState();
if (state === 'missing') {
  must('docker', ['run', '-d', '--name', container, '--init',
    '-v', 'agents-tray-e2e-nuget:/home/tester/.nuget',
    '-v', 'agents-tray-e2e-pnpm:/home/tester/.local/share/pnpm',
    image, 'sleep', 'infinity']);
} else if (state === 'stopped') {
  must('docker', ['start', container]);
}
syncSources();

if (args[0] === '--shell') {
  process.exit(run('docker', ['exec', '-it', '-w', `${workdir}/tests/e2e`, container, 'bash']));
}

const quoted = args.map((arg) => `'${arg.replaceAll("'", "'\\''")}'`).join(' ');
const status = run('docker', ['exec', '-w', `${workdir}/tests/e2e`, container, 'bash', '-c',
  'pnpm install --frozen-lockfile && node scripts/build-app.mjs && ' +
  `E2E_SKIP_BUILD=1 xvfb-run -a -s '-screen 0 1920x1080x24' dbus-run-session -- pnpm exec playwright test ${quoted}`]);

fs.rmSync(results, { recursive: true, force: true });
run('docker', ['cp', `${container}:${workdir}/tests/e2e/test-results`, results]);
process.exit(status);
