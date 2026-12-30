// Builds what the end-to-end tests run: the test build of this OS's client and the sandbox's stand-ins
// (e2e/sandbox/AgentsToolkit.Sandbox: the agents, wt, winget) as one single-file executable in e2e/.build/sandbox.
//
// Windows: the WinUI client built with -p:TestEngine=true (the test engine and the sandbox compiled in, output in
// bin/test-engine); the CLI and the backend are restored first, since its Debug build copies them next to the app
// without restoring them. macOS: the Swift client (frontend/macos), a debug bundle with its test engine in
// e2e/.build/macos. Linux: the Python client (frontend/linux) staged with its test engine into e2e/.build/linux-app
// (scripts/stage-linux-client.sh --test-engine), and the test builds of the CLI and the backend published beside its
// agents-toolkit launcher, where an installed client finds them.
import { spawnSync } from 'node:child_process';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const arch = process.arch === 'arm64' ? 'arm64' : 'x64';
const rid = process.platform === 'win32' ? `win-${arch}` : process.platform === 'darwin' ? `osx-${arch}` : `linux-${arch}`;
const linuxApp = 'e2e/.build/linux-app';

function run(program, ...args) {
  console.log(`[build-app] ${program} ${args.join(' ')}`);
  const result = spawnSync(program, args, { cwd: repoRoot, stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
}

function dotnet(...args) {
  run('dotnet', ...args);
}

/** The WinUI client's test build, per platform (x64, ARM64), not AnyCPU. */
function buildWindowsClient() {
  dotnet('restore', 'backend/src/AgentsToolkit.Cli/AgentsToolkit.Cli.csproj', '-p:TestEngine=true');
  dotnet('restore', 'backend/src/AgentsToolkit.BackendHost/AgentsToolkit.BackendHost.csproj', '-p:TestEngine=true');
  dotnet('build', 'frontend/windows/src/AgentsToolkit.WinUI/AgentsToolkit.WinUI.csproj', '-p:TestEngine=true',
    `-p:Platform=${arch === 'arm64' ? 'ARM64' : 'x64'}`, '-nologo', '-v', 'minimal');
}

/** The Swift client's debug bundle with its test engine. */
function buildMacClient() {
  console.log('[build-app] frontend/macos/scripts/build-app.sh e2e/.build/macos debug (test build)');
  const swift = spawnSync('bash', ['frontend/macos/scripts/build-app.sh', 'e2e/.build/macos', 'debug'], {
    cwd: repoRoot, stdio: 'inherit', env: { ...process.env, AGENTS_TOOLKIT_TEST_BUILD: '1' },
  });
  if (swift.error) throw swift.error;
  if (swift.status !== 0) process.exit(swift.status ?? 1);
}

/** The Python client with its engine, and the test builds of the CLI, the backend and the server part beside its launcher. */
function buildLinuxClient() {
  fs.rmSync(path.join(repoRoot, linuxApp), { recursive: true, force: true });
  run('bash', 'scripts/stage-linux-client.sh', '--test-engine', linuxApp);
  for (const project of ['backend/src/AgentsToolkit.Cli/AgentsToolkit.Cli.csproj',
    'backend/src/AgentsToolkit.BackendHost/AgentsToolkit.BackendHost.csproj',
    'backend/src/AgentsToolkit.ServerHost/AgentsToolkit.ServerHost.csproj']) {
    dotnet('publish', project, '-c', 'Debug', '-r', rid, '-p:TestEngine=true', '--self-contained', 'false', '-nologo',
      '-v', 'minimal', '-o', linuxApp);
  }
}

if (process.platform === 'win32') {
  buildWindowsClient();
} else if (process.platform === 'darwin') {
  buildMacClient();
} else {
  buildLinuxClient();
}
dotnet('publish', 'e2e/sandbox/AgentsToolkit.Sandbox/AgentsToolkit.Sandbox.csproj', '-c', 'Release', '-r', rid,
  '--self-contained', 'false', '-p:PublishSingleFile=true', '-nologo', '-v', 'minimal',
  '-o', 'e2e/.build/sandbox');
// macOS: the test bundle carries no helpers, so the test build's CLI, backend and server part (the fake server's relay
// runs it) are published on their own (the harness installs them into each sandbox's data folder, where the app's
// helper setup puts them).
if (process.platform === 'darwin') {
  dotnet('publish', 'backend/src/AgentsToolkit.Cli/AgentsToolkit.Cli.csproj', '-c', 'Debug', '-r', rid, '-p:TestEngine=true',
    '--self-contained', 'false', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '-nologo',
    '-v', 'minimal', '-o', 'e2e/.build/cli');
  dotnet('publish', 'backend/src/AgentsToolkit.BackendHost/AgentsToolkit.BackendHost.csproj', '-c', 'Debug', '-r', rid,
    '-p:TestEngine=true', '--self-contained', 'false', '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true', '-nologo', '-v', 'minimal', '-o', 'e2e/.build/backend');
  dotnet('publish', 'backend/src/AgentsToolkit.ServerHost/AgentsToolkit.ServerHost.csproj', '-c', 'Debug', '-r', rid,
    '-p:TestEngine=true', '--self-contained', 'false', '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true', '-nologo', '-v', 'minimal', '-o', 'e2e/.build/server');
}
