// Builds what the end-to-end tests run: the test build of this OS's client and the sandbox's stand-ins
// (e2e/sandbox/AgentsTray.Sandbox: the agents, wt, winget) as one single-file executable in e2e/.build/sandbox. On Windows
// and Linux the client is the MAUI head (-p:TestEngine=true: the test engine and the sandbox compiled in, output in
// bin/test-engine; the CLI and the backend are restored first, the head's Debug build copies them next to the app). On
// macOS it is the Swift client (frontend/macos): a debug bundle with its test engine in e2e/.build/macos.
import { spawnSync } from 'node:child_process';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const head = process.platform === 'win32'
  ? 'frontend/maui/src/AgentsTray.App.Windows/AgentsTray.App.Windows.csproj'
  : process.platform === 'darwin'
    ? null
    : 'frontend/maui/src/AgentsTray.App.Linux/AgentsTray.App.Linux.csproj';
const arch = process.arch === 'arm64' ? 'arm64' : 'x64';
const rid = process.platform === 'win32' ? `win-${arch}` : process.platform === 'darwin' ? `osx-${arch}` : `linux-${arch}`;

function dotnet(...args) {
  console.log(`[build-app] dotnet ${args.join(' ')}`);
  const result = spawnSync('dotnet', args, { cwd: repoRoot, stdio: 'inherit' });
  if (result.error) throw result.error;
  if (result.status !== 0) process.exit(result.status ?? 1);
}

dotnet('restore', 'backend/src/AgentsTray.Cli/AgentsTray.Cli.csproj', '-p:TestEngine=true');
dotnet('restore', 'backend/src/AgentsTray.BackendHost/AgentsTray.BackendHost.csproj', '-p:TestEngine=true');
if (head) {
  dotnet('build', head, '-p:TestEngine=true', '-nologo', '-v', 'minimal');
} else {
  console.log('[build-app] frontend/macos/scripts/build-app.sh e2e/.build/macos debug (test build)');
  const swift = spawnSync('bash', ['frontend/macos/scripts/build-app.sh', 'e2e/.build/macos', 'debug'], {
    cwd: repoRoot, stdio: 'inherit', env: { ...process.env, AGENTS_TRAY_TEST_BUILD: '1' },
  });
  if (swift.error) throw swift.error;
  if (swift.status !== 0) process.exit(swift.status ?? 1);
}
dotnet('publish', 'e2e/sandbox/AgentsTray.Sandbox/AgentsTray.Sandbox.csproj', '-c', 'Release', '-r', rid,
  '--self-contained', 'false', '-p:PublishSingleFile=true', '-nologo', '-v', 'minimal',
  '-o', 'e2e/.build/sandbox');
// macOS: the test bundle carries no helpers, so the test build's CLI and backend are published on their own (the harness
// installs them into each sandbox's data folder, where the app's helper setup puts them).
if (process.platform === 'darwin') {
  dotnet('publish', 'backend/src/AgentsTray.Cli/AgentsTray.Cli.csproj', '-c', 'Debug', '-r', rid, '-p:TestEngine=true',
    '--self-contained', 'false', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '-nologo',
    '-v', 'minimal', '-o', 'e2e/.build/cli');
  dotnet('publish', 'backend/src/AgentsTray.BackendHost/AgentsTray.BackendHost.csproj', '-c', 'Debug', '-r', rid,
    '-p:TestEngine=true', '--self-contained', 'false', '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true', '-nologo', '-v', 'minimal', '-o', 'e2e/.build/backend');
}
