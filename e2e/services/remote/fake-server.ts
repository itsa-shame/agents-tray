import * as crypto from 'node:crypto';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { isWindows } from '../../helpers/paths';
import type { Sandbox } from '../sandbox/sandbox';
import type { ServerCall, ServerScenario, ServerState } from './server-scenario';

/** A tmux session of the stand-in on a fake server (its record). */
export interface ServerSession {
  readonly name: string;
  readonly hostPid: number;
  readonly programPid: number;
  readonly folder: string;
  readonly program: string[];
  readonly agent?: string;
  readonly account?: string;
}

/** The service user's home as a fake server on Windows names it (ServerPaths.WindowsHome). */
const WINDOWS_HOME = '/home/agents-toolkit';

/**
 * Whether the fake servers' backend is played (Windows) rather than this build's real server-mode backend (macOS,
 * Linux): ServerBackends in the sandbox. What a played backend leaves out is in docs/testing/harness/remote.md.
 */
export const PLAYED_BACKEND = isWindows;

/** The host key every fake server presents unless its scenario names another (ScenarioHostKey.Default). */
const DEFAULT_HOST_KEY = { type: 'ssh-ed25519', base64: 'AAAAC3NzaC1lZDI1NTE5AAAAIBERERERERERERERERERERERERERERERERERERERERER' };

/**
 * A fake server of a sandbox (`<sandbox>/s/<n>/`, e2e/sandbox/AgentsToolkit.Sandbox/Storage/Servers): the scenario the
 * stand-ins follow (change it at any time), the state setup left, the calls they played, the service user's home and the
 * tmux stand-in's sessions — their screens, typed input, detaching. docs/testing/harness/remote.md.
 */
export class FakeServer {
  readonly root: string;
  /** The service user's home on this disk. */
  readonly home: string;

  constructor(sandbox: Sandbox, index: number, scenario: ServerScenario) {
    this.root = path.join(sandbox.root, 's', String(index));
    this.home = path.join(this.root, 'h');
    fs.mkdirSync(this.home, { recursive: true });
    this.write(scenario);
  }

  get scenarioFile(): string {
    return path.join(this.root, 'server.json');
  }

  scenario(): ServerScenario {
    return JSON.parse(fs.readFileSync(this.scenarioFile, 'utf8')) as ServerScenario;
  }

  get id(): string {
    return this.scenario().id ?? 's1';
  }

  get address(): string {
    return this.scenario().address ?? '203.0.113.10';
  }

  get port(): number {
    return this.scenario().port ?? 22;
  }

  /** The scenario replaced (written whole, then moved over the old file: a stand-in never reads half of it). */
  write(scenario: ServerScenario): void {
    const staged = `${this.scenarioFile}.${process.pid}.tmp`;
    fs.writeFileSync(staged, JSON.stringify(scenario, null, 2));
    // Windows refuses the move while a stand-in has the old file open, which it does for a moment only.
    for (let left = 50; ; left--) {
      try {
        fs.renameSync(staged, this.scenarioFile);
        return;
      } catch (error) {
        if (!isWindows || left === 0 || (error as NodeJS.ErrnoException).code !== 'EPERM') throw error;
        Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, 20);
      }
    }
  }

  /** The scenario with these keys changed. */
  update(change: Partial<ServerScenario>): void {
    this.write({ ...this.scenario(), ...change });
  }

  /** Running connections end (as keep-alives go unanswered) and new ones time out, until restored. */
  cut(): void {
    this.update({ connection: 'cut' });
  }

  restore(): void {
    this.update({ connection: 'up' });
  }

  state(): ServerState {
    const file = path.join(this.root, 'state.json');
    return fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) as ServerState : {};
  }

  /** The host key the server presents: its type and its SHA-256 fingerprint as ssh-keygen -lf prints it there. */
  hostKey(): { type: string; fingerprint: string } {
    const key = this.scenario().hostKey ?? DEFAULT_HOST_KEY;
    const digest = crypto.createHash('sha256').update(Buffer.from(key.base64, 'base64')).digest('base64');
    return { type: key.type, fingerprint: `SHA256:${digest.replace(/=+$/, '')}` };
  }

  /**
   * The server part there made another build, as an older tray's would be (its record and the build its backend says
   * hello with); an update replaces it as it replaces a real one. Written while no stand-in writes the state (a test
   * step between calls).
   */
  installedBuild(build: string): void {
    const state = this.state() as Record<string, unknown> & ServerState;
    if (!state.record) throw new Error('the fake server has no install record: set it up first');
    this.writeState({ ...state, build, record: { ...state.record, build } });
  }

  private writeState(state: ServerState): void {
    const file = path.join(this.root, 'state.json');
    const staged = `${file}.${process.pid}.tmp`;
    fs.writeFileSync(staged, JSON.stringify(state, null, 2));
    fs.renameSync(staged, file);
  }

  /** The calls the stand-ins played, oldest first; those of a program, or of a kind too. */
  calls(program?: string, kind?: string): ServerCall[] {
    const file = path.join(this.root, 'calls.jsonl');
    if (!fs.existsSync(file)) return [];
    return fs.readFileSync(file, 'utf8').split('\n').filter((line) => line.trim().length > 0)
      .map((line) => JSON.parse(line) as ServerCall)
      .filter((call) => (program === undefined || call.program === program) && (kind === undefined || call.kind === kind));
  }

  /** The tmux stand-in's running sessions. */
  sessions(): ServerSession[] {
    const folder = this.sessionsFolder();
    if (!fs.existsSync(folder)) return [];
    return fs.readdirSync(folder).filter((name) => name.endsWith('.json') && !name.endsWith('.start.json'))
      .flatMap((name) => {
        try {
          return [JSON.parse(fs.readFileSync(path.join(folder, name), 'utf8')) as ServerSession];
        } catch {
          return [];
        }
      });
  }

  /** What the session's program printed so far (its screen as an attaching terminal shows it). */
  screen(launch: string): string {
    const file = path.join(this.sessionsFolder(), `${launch}.screen`);
    return fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '';
  }

  /** Text typed into the session (a line ends with `\n`). */
  type(launch: string, text: string): void {
    fs.appendFileSync(path.join(this.sessionsFolder(), `${launch}.input`), text);
  }

  /** Every terminal attached to the session detaches (tmux's detach-client). */
  detach(launch: string): void {
    fs.writeFileSync(path.join(this.sessionsFolder(), `${launch}.detach`), String(Date.now()));
  }

  /** The terminals attached to the session now (their ssh stand-ins' pids). */
  clients(launch: string): number[] {
    const folder = path.join(this.sessionsFolder(), `${launch}.clients`);
    return fs.existsSync(folder) ? fs.readdirSync(folder).map(Number) : [];
  }

  /** A path under the service user's home as the server names it (the copies' folders, the agents). */
  serverPath(relative: string): string {
    return isWindows ? `${WINDOWS_HOME}/${relative.replace(/\\/g, '/')}` : path.join(this.home, relative);
  }

  /**
   * The server backend's data folder on this disk (its `folders/aside`…): a Linux server's `~/.local/share/AgentsToolkit`,
   * as the played backend (Windows) and Linux's real one keep it; on macOS the real server-mode backend runs on the Mac
   * and keeps macOS's `~/Library/Application Support/AgentsToolkit` (AppPaths).
   */
  dataFolder(): string {
    const base = process.platform === 'darwin' ? ['Library', 'Application Support'] : ['.local', 'share'];
    return path.join(this.home, ...base, 'AgentsToolkit');
  }

  /** The file on this disk that a server path names. */
  onDisk(serverPath: string): string {
    if (!isWindows) return serverPath;
    if (serverPath === WINDOWS_HOME) return this.home;
    if (serverPath.startsWith(`${WINDOWS_HOME}/`)) return path.join(this.home, ...serverPath.slice(WINDOWS_HOME.length + 1).split('/'));
    throw new Error(`${serverPath} is not under the fake server's home`);
  }

  private sessionsFolder(): string {
    return path.join(this.root, 'tmux', 'sessions');
  }
}
