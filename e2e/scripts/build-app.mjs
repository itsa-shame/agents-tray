// Builds what the end-to-end tests run: the test build of this OS's client (Windows: the WinUI client; macOS, Linux: the
// MAUI head) (-p:TestEngine=true: the test engine and the
// sandbox compiled in, output in bin/test-engine) and the sandbox's stand-ins (e2e/sandbox/AgentsTray.Sandbox: the agents, wt,
// winget) as one single-file executable in e2e/.build/sandbox. The CLI and the backend are restored first: the head's Debug build copies
// them next to the app without restoring them.
import { spawnSync } from 'node:child_process';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const head = process.platform === 'win32'
  ? 'frontend/windows/src/AgentsTray.WinUI/AgentsTray.WinUI.csproj'
  : process.platform === 'darwin'
    ? 'frontend/maui/src/AgentsTray.App.Mac/AgentsTray.App.Mac.csproj'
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
// The WinUI client builds per platform (x64, ARM64), not AnyCPU.
const platform = process.platform === 'win32' ? [`-p:Platform=${arch === 'arm64' ? 'ARM64' : 'x64'}`] : [];
dotnet('build', head, '-p:TestEngine=true', ...platform, '-nologo', '-v', 'minimal');
dotnet('publish', 'e2e/sandbox/AgentsTray.Sandbox/AgentsTray.Sandbox.csproj', '-c', 'Release', '-r', rid,
  '--self-contained', 'false', '-p:PublishSingleFile=true', '-nologo', '-v', 'minimal',
  '-o', 'e2e/.build/sandbox');
// macOS: a Debug bundle carries no helpers, so the test build's CLI and backend are published on their own (the harness
// installs them into each sandbox's data folder, where the app's helper setup puts them).
if (process.platform === 'darwin') {
  dotnet('publish', 'backend/src/AgentsTray.Cli/AgentsTray.Cli.csproj', '-c', 'Debug', '-r', rid, '-p:TestEngine=true',
    '--self-contained', 'false', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '-nologo',
    '-v', 'minimal', '-o', 'e2e/.build/cli');
  dotnet('publish', 'backend/src/AgentsTray.BackendHost/AgentsTray.BackendHost.csproj', '-c', 'Debug', '-r', rid,
    '-p:TestEngine=true', '--self-contained', 'false', '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true', '-nologo', '-v', 'minimal', '-o', 'e2e/.build/backend');
}
