import type { TrayClient } from '../../services/clients';
import type { AppWindow, ElementProps, Locator } from '../../services/engine/locator';
import { eventually } from '../../helpers/wait';
import { AddMachineWindow } from '../machines/add-machine-window';

/** The steps of Add subscription (AddSubscriptionStep), as the header's ids name them. */
export type AddSubscriptionStep =
  | 'Machine' | 'Agent' | 'Server' | 'HostKey' | 'Access' | 'Check' | 'Install' | 'Subscription';

/** A machine the Machine step offers: its value (`local`, a server's id, or the new server) and what it says. */
export interface MachineChoice {
  readonly id: string;
  readonly text: string;
  readonly detail: string;
  readonly checked: boolean;
  readonly enabled: boolean;
}

const CLOSE_TIMEOUT_MS = 10_000;
const WAIT_TIMEOUT_MS = 60_000;

/**
 * The Add subscription window (`add-subscription`; docs/remote-agents/ui.md): the header
 * (`add-subscription-step:<step>`), the Machine step (`add-subscription-machine:<id>`, `add-subscription-new-server`),
 * the agent's install (`add-subscription-method:<method>`), Add machine's steps for a new server (`server`, the same ids
 * as the Add machine window's), and the Subscription step's forms: Claude's token, another folder, the sign-in.
 */
export class AddSubscriptionWindow {
  readonly window: AppWindow;
  readonly back: Locator;
  readonly next: Locator;
  readonly close: Locator;
  readonly busy: Locator;
  readonly error: Locator;
  readonly newServer: Locator;
  // The agent's install
  readonly installIntro: Locator;
  readonly installHelp: Locator;
  readonly install: Locator;
  // Claude's token
  readonly name: Locator;
  readonly token: Locator;
  readonly getToken: Locator;
  readonly tokenNote: Locator;
  readonly tokenError: Locator;
  /** Claude: the setup-token form instead of the folder's, and back. */
  readonly useToken: Locator;
  readonly useFolder: Locator;
  // Another folder (Claude's too: a CLAUDE_CONFIG_DIR with its own sign-in)
  readonly folderName: Locator;
  readonly folderWarning: Locator;
  readonly folderError: Locator;
  // The main subscription's sign-in
  readonly signInIntro: Locator;
  /** The name the main subscription gets before its sign-in (empty: the one it has stays) and why one was refused. */
  readonly signInName: Locator;
  readonly signInNameError: Locator;
  readonly signIn: Locator;
  readonly signedIn: Locator;
  /** Add, or Add and sign in. */
  readonly add: Locator;
  /** A new server's steps inside this window. */
  readonly server: AddMachineWindow;

  constructor(private readonly app: TrayClient) {
    this.window = app.window('add-subscription');
    const id = (name: string): Locator => this.window.byId(`add-subscription-${name}`);
    this.back = id('back');
    this.next = id('next');
    this.close = id('close');
    this.busy = id('busy');
    this.error = id('error');
    this.newServer = id('new-server');
    this.installIntro = id('install-intro');
    this.installHelp = id('install-help');
    this.install = id('install');
    this.name = id('name');
    this.token = id('token');
    this.getToken = id('get-token');
    this.tokenNote = id('token-note');
    this.tokenError = id('token-error');
    this.useToken = id('use-token');
    this.useFolder = id('use-folder');
    this.folderName = id('folder-name');
    this.folderWarning = id('folder-warning');
    this.folderError = id('folder-error');
    this.signInIntro = id('sign-in-intro');
    this.signInName = id('sign-in-name');
    this.signInNameError = id('sign-in-name-error');
    this.signIn = id('sign-in');
    this.signedIn = id('signed-in');
    this.add = id('add');
    this.server = new AddMachineWindow(app, {
      window: 'add-subscription', steps: 'add-subscription-steps', stepPrefix: 'add-subscription-step:',
    });
  }

  async waitOpen(): Promise<this> {
    await this.app.waitForWindow('add-subscription');
    return this;
  }

  async isOpen(): Promise<boolean> {
    return (await this.app.windowNames()).includes('add-subscription');
  }

  async waitClosed(timeoutMs = CLOSE_TIMEOUT_MS): Promise<void> {
    await eventually(async () => (await this.isOpen()) ? undefined : true, {
      timeoutMs,
      message: () => `The Add subscription window was still open after ${timeoutMs} ms.`,
    });
  }

  /** A machine's row: `local`, a server's id. */
  machine(id: string): Locator {
    return this.window.byId(`add-subscription-machine:${id}`);
  }

  method(name: string): Locator {
    return this.window.byId(`add-subscription-method:${name}`);
  }

  seed(item: string): Locator {
    return this.window.byId(`seed:${item}`);
  }

  stepHeader(step: AddSubscriptionStep): Locator {
    return this.window.byId(`add-subscription-step:${step}`);
  }

  /** The header's steps, left to right. */
  async path(): Promise<AddSubscriptionStep[]> {
    const items = await this.window.byId('add-subscription-step:*').queryAll();
    return items.filter((item) => item.visible)
      .sort((a, b) => (a.bounds?.x ?? 0) - (b.bounds?.x ?? 0))
      .map((item) => (item.id ?? '').replace('add-subscription-step:', '') as AddSubscriptionStep);
  }

  /** Waits until the header marks that step as current. */
  async waitForStep(step: AddSubscriptionStep, timeoutMs = WAIT_TIMEOUT_MS): Promise<void> {
    await this.stepHeader(step).waitFor({ match: { 'model.IsCurrent': true }, timeoutMs });
  }

  /** The Machine step's rows as shown. */
  async machines(): Promise<MachineChoice[]> {
    const rows = await this.window.byId('add-subscription-machine:*').queryAll();
    const created = await this.newServer.query();
    return [...rows, ...(created ? [created] : [])].filter((row) => row.visible).map(choiceOf);
  }

  /** Chooses a machine (`local`, a server's id, or `new`) and goes on with Next. */
  async chooseMachine(id: string): Promise<void> {
    await (id === 'new' ? this.newServer : this.machine(id)).click();
    await this.next.click();
  }

  /** Claude's token form (from the folder's, which comes first): names the subscription, pastes the token, adds it. */
  async addToken(name: string, token: string): Promise<void> {
    await this.showTokenForm();
    await this.name.fill(name);
    await this.token.fill(token);
    await this.add.click();
  }

  /** Claude on this computer, where it is installed: Next on the machine step, then the token's form; the window closes. */
  async addTokenHere(name: string, token: string): Promise<void> {
    await this.waitOpen();
    await this.next.click();
    await this.waitForStep('Subscription');
    await this.addToken(name, token);
    await this.waitClosed();
  }

  /** Claude's token form in place of the folder's (the folder's comes first). */
  async showTokenForm(): Promise<void> {
    if ((await this.name.query())?.visible) return;

    await this.useToken.click();
    await this.name.waitFor({ state: 'visible' });
  }

  /** Another folder's form: names the subscription and adds it (its folder is seeded, then the sign-in starts). */
  async addFolder(name: string): Promise<void> {
    await this.folderName.fill(name);
    await this.add.click();
  }
}

function choiceOf(row: ElementProps): MachineChoice {
  const model = row.model ?? {};
  return {
    id: String(model.Value ?? ''),
    text: String(model.Text ?? ''),
    detail: String(model.Detail ?? ''),
    checked: model.IsChecked === true,
    enabled: model.IsEnabled === true,
  };
}
