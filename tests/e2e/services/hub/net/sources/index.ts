import type { Backends } from '../backends/state';
import type { EmulatorBuilds } from '../emulator-builds';
import type { NetRoute } from '../types';
import { gitHubRoutes } from './github';
import { installRoutes } from './installs';
import { npmRoutes } from './npm';
import { wingetRoutes } from './winget';

/**
 * The infrastructure the agents are installed and listed from (docs/testing/harness/agents.md), as the hub serves it
 * under `/net/<host>/…`: the agents' own installers and their downloads, the npm registry (the sandbox's real npm uses
 * it), WinGet's source (the WinGet stand-in reads it) and GitHub (Codex's tags and assets, winget-pkgs). Every download
 * is a build of the agent emulator for the version asked for. The hub asks these before the agents' backends.
 */
export function installSources(backends: () => Backends, builds: EmulatorBuilds, hubUrl: string): NetRoute[] {
  return [installRoutes(backends, builds, hubUrl), npmRoutes(backends, builds), wingetRoutes(backends, builds),
    gitHubRoutes(backends, builds)];
}
