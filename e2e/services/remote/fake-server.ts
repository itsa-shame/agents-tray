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
const WINDOWS_HOME = '/home/agents-tray';

/**
 * A fake server of a sandbox (`<sandbox>/s/<n>/`, e2e/sandbox/AgentsTray.Sandbox/Storage/Servers): the scenario the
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
    fs.renameSync(staged, this.scenarioFile);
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
