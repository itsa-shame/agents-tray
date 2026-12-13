import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import type { WindowName } from '../../services/engine/protocol';
import { eventually } from '../../helpers/wait';
import { CleanForm } from './clean-form';
import { RunSteps } from './run-steps';

/** The steps of Add machine (AddMachineStep), as the step header's ids name them. */
export type AddMachineStep = 'Server' | 'HostKey' | 'Access' | 'Check' | 'Install';

/** How the setup login signs in (SetupAuth). */
export type SetupAuth = 'Password' | 'KeyFile' | 'SshConfig';

/** An agent the window can install there (AgentKind). */
export type AgentName = 'Claude' | 'Codex' | 'Antigravity';

/** What the Server step is filled with. */
export interface ServerFields {
  readonly address: string;
  readonly port?: number;
  readonly login: string;
  readonly auth?: SetupAuth;
  readonly password?: string;
  readonly keyFile?: string;
}

/** Where the steps run: the Add machine window, or the Add subscription window's new server (its header names them). */
export interface AddMachineHost {
  readonly window: WindowName;
  /** The header's id; its steps are `<stepPrefix><step>`. */
  readonly steps: string;
  readonly stepPrefix: string;
}

const OWN_WINDOW: AddMachineHost = { window: 'add-machine', steps: 'add-machine-steps', stepPrefix: 'add-machine-step:' };

const CLOSE_TIMEOUT_MS = 10_000;
const CALL_TIMEOUT_MS = 30_000;
const SETUP_TIMEOUT_MS = 180_000;

/**
 * The Add machine window (`add-machine`; docs/remote-agents/ui.md): the step header (`add-machine-step:<step>`),
 * Server → Host key → Access → Check → Install with each step's fields and buttons, the busy line, the step's error,
 * Back; the setup's run; Clean first in place. The actions a person takes, each waiting for what the window shows next.
 */
export class AddMachineWindow {
  readonly window: AppWindow;
  readonly back: Locator;
  readonly busy: Locator;
  readonly error: Locator;
  // Server
  readonly address: Locator;
  readonly port: Locator;
  readonly login: Locator;
  readonly keyFile: Locator;
  readonly browse: Locator;
  readonly password: Locator;
  /** "Password:", or a key login's "sudo password (if sudo asks for one):". */
  readonly passwordLabel: Locator;
  readonly passwordAgain: Locator;
  readonly next: Locator;
  // Host key
  readonly keyType: Locator;
  readonly fingerprint: Locator;
  readonly keyTrusted: Locator;
  readonly keyMoved: Locator;
  readonly trust: Locator;
  // Access
  readonly name: Locator;
  readonly key: Locator;
  readonly newKey: Locator;
  readonly noKeys: Locator;
  readonly note: Locator;
  readonly check: Locator;
  // Check
  readonly findings: Locator;
  readonly refusal: Locator;
  readonly existing: Locator;
  readonly setup: Locator;
  readonly cleanFirst: Locator;
  // Install
  readonly cancelRun: Locator;
  readonly retry: Locator;
  readonly done: Locator;
  /** Next after the setup, inside the Add subscription window. */
  readonly continue: Locator;
  readonly close: Locator;
  /** Inside the Add subscription window: why its agent stays ticked. */
  readonly requiredAgent: Locator;
  readonly run: RunSteps;
  /** Clean first: the clean's choices and run in the check step. */
  readonly clean: CleanForm;

  constructor(private readonly app: TrayClient, private readonly host: AddMachineHost = OWN_WINDOW) {
    this.window = app.window(host.window);
    const id = (name: string): Locator => this.window.byId(`add-machine-${name}`);
    this.back = id('back');
    this.busy = id('busy');
    this.error = id('error');
    this.address = id('address');
    this.port = id('port');
    this.login = id('login');
    this.keyFile = id('key-file');
    this.browse = id('browse');
    this.password = id('password');
    this.passwordLabel = id('password-label');
    this.passwordAgain = id('password-again');
    this.next = id('next');
    this.keyType = id('key-type');
    this.fingerprint = id('fingerprint');
    this.keyTrusted = id('key-trusted');
    this.keyMoved = id('key-moved');
    this.trust = id('trust');
    this.name = id('name');
    this.key = id('key');
    this.newKey = id('new-key');
    this.noKeys = id('no-keys');
    this.note = id('note');
    this.check = id('check');
    this.findings = id('findings');
    this.refusal = id('refusal');
    this.existing = id('existing');
    this.setup = id('setup');
    this.cleanFirst = id('clean-first');
    this.cancelRun = id('cancel-run');
    this.retry = id('retry');
    this.done = id('done');
    this.continue = id('continue');
    this.close = id('close');
    this.requiredAgent = id('required-agent');
    this.run = new RunSteps(this.window);
    this.clean = new CleanForm(this.window);
  }

  async waitOpen(): Promise<this> {
    await this.app.waitForWindow(this.host.window);
    return this;
  }

  async isOpen(): Promise<boolean> {
    return (await this.app.windowNames()).includes(this.host.window);
  }

  async waitClosed(timeoutMs = CLOSE_TIMEOUT_MS): Promise<void> {
    await eventually(async () => (await this.isOpen()) ? undefined : true, {
      timeoutMs,
      message: () => `The Add machine window was still open after ${timeoutMs} ms.`,
    });
  }

  auth(kind: SetupAuth): Locator {
    return this.window.byId(`add-machine-auth:${kind}`);
  }

  agent(name: AgentName): Locator {
    return this.window.byId(`add-machine-agent:${name}`);
  }

  stepHeader(step: AddMachineStep): Locator {
    return this.window.byId(`${this.host.stepPrefix}${step}`);
  }

  /** The step the header marks as current. */
  async currentStep(): Promise<AddMachineStep | undefined> {
    const items = await this.window.byId(`${this.host.stepPrefix}*`).queryAll();
    const current = items.find((item) => item.model?.IsCurrent === true);
    return current?.id?.replace(this.host.stepPrefix, '') as AddMachineStep | undefined;
  }

  /** Waits until the header marks that step as current. */
  async waitForStep(step: AddMachineStep, timeoutMs = CALL_TIMEOUT_MS): Promise<void> {
    await this.stepHeader(step).waitFor({ match: { 'model.IsCurrent': true }, timeoutMs });
  }

  /** The header's texts as shown, left to right ("1", "Server", "2", "Host key"…). */
  async headerTexts(): Promise<readonly string[]> {
    return (await this.window.byId(this.host.steps).query())?.texts ?? [];
  }

  /** The step's error and its detail as shown; empty while there is none. */
  async errorTexts(): Promise<readonly string[]> {
    const error = await this.error.query();
    return error?.visible ? error.texts ?? [] : [];
  }

  /** Fills the Server step (the password box last), as a person types it. */
  async fillServer(fields: ServerFields): Promise<void> {
    await this.address.fill(fields.address);
    await this.port.fill(String(fields.port ?? 22));
    await this.login.fill(fields.login);
    await this.auth(fields.auth ?? 'Password').click();
    if (fields.keyFile !== undefined) await this.keyFile.fill(fields.keyFile);
    if (fields.password !== undefined) await this.password.fill(fields.password);
  }

  /** Next on the Server step; waits until the host key's read ended (its step, or an error on Server). */
  async readHostKey(): Promise<void> {
    await this.next.click();
    await this.waitIdle();
  }

  /** Trust and continue (Next for a trusted key); waits for the keys to be read on Access. */
  async trustKey(): Promise<void> {
    await this.trust.click();
    await this.waitForStep('Access');
    await this.waitIdle();
  }

  /** Check the server; waits until the probe returned (Check, or back on Server with the login's reason). */
  async checkServer(): Promise<void> {
    await this.check.click();
    await this.waitIdle(60_000);
  }

  /** Set up (or its other names); waits for the run's end: the result, or the failure. */
  async setUp(timeoutMs = SETUP_TIMEOUT_MS): Promise<void> {
    await this.setup.click();
    await this.waitForStep('Install');
    await eventually(async () => {
      const done = await this.done.query();
      return done?.visible || await this.run.failureShown() ? true : undefined;
    }, { timeoutMs, intervalMs: 300, message: async () => `The setup did not end: ${JSON.stringify(await this.run.steps())}` });
  }

  /** Server, host key, access (a new key pair when `~/.ssh` has none) and check in one go: the probe's answer shown. */
  async throughCheck(fields: ServerFields, name?: string): Promise<void> {
    await this.fillServer(fields);
    await this.readHostKey();
    await this.trustKey();
    await this.ensureKey();
    if (name !== undefined) await this.name.fill(name);
    await this.checkServer();
  }

  /** On Access: New key pair when `~/.ssh` holds no public key yet ("No key in ~/.ssh yet"). */
  async ensureKey(): Promise<void> {
    if (!(await this.noKeys.query())?.visible) return;
    await this.newKey.click();
    await this.waitIdle();
  }

  /** Waits while a call is on its way (the busy line shown). */
  async waitIdle(timeoutMs = CALL_TIMEOUT_MS): Promise<void> {
    await eventually(async () => ((await this.busy.query())?.visible ? undefined : true), {
      timeoutMs,
      intervalMs: 200,
      message: () => `Add machine stayed busy for ${timeoutMs} ms.`,
    });
  }
}
