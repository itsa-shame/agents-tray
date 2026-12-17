import type { TrayClient } from '../../services/clients';
import type { AppWindow, Locator } from '../../services/engine/locator';
import { eventually } from '../../helpers/wait';
import { RunSteps } from '../machines/run-steps';
import { FolderDetails } from './folder-details';
import { SettingsWindow } from './settings-window';

/** A row of the machines table (MachineRow). */
export interface MachineRowModel {
  readonly id: string;
  readonly Id: string;
  readonly Name: string;
  readonly Address: string;
  readonly State: string;
  /** `Normal`, `Busy`, `Caution`, `Critical`: the state's colour. */
  readonly Level: string;
  readonly IsSelected: boolean;
  readonly IsEditing: boolean;
}

/** A session of the Mutagen page's table (MutagenSessionRow). */
export interface MutagenSessionModel {
  readonly id: string;
  readonly Folder: string;
  readonly Server: string;
  readonly Status: string;
  readonly Level: string;
  readonly Cycles: string;
  readonly Detail: string;
}

/** A row of the shown server's folders (FolderRow). */
export interface FolderRowModel {
  readonly id: string;
  readonly LocalFolder: string;
  readonly ServerFolder: string;
  readonly State: string;
  readonly Level: string;
  /** When the files were last synchronized and from which side ("14:03, from the server"); only where the client shows it. */
  readonly Synced?: string;
  readonly IsSelected: boolean;
}

const ROW_TIMEOUT_MS = 30_000;

/**
 * Settings › Machines (MachinesPage; docs/remote-agents/ui.md): the machines table (`machine:<id>` rows, "+ − ✎", the
 * rename editor), the selected server's details (connection, problem, address, key, build, Update… opening its sheet
 * with the run, Clean…, the links to its pages) and its folders (`folder:<local folder>` rows, "+ −") with the selected mapping's details.
 * The folders are on a page of their own, Machines › Folder sync, where the client has it (Windows, macOS): `openFolders` gets
 * there through the server's "Folders on …" link, and stays on Machines where the folders are under the details.
 */
export class MachinesPage {
  readonly settings: SettingsWindow;
  readonly add: Locator;
  readonly remove: Locator;
  readonly rename: Locator;
  readonly nameEditor: Locator;
  readonly nameSave: Locator;
  readonly nameError: Locator;
  readonly details: Locator;
  readonly connection: Locator;
  readonly problem: Locator;
  readonly address: Locator;
  readonly key: Locator;
  readonly build: Locator;
  /** Update…: the update's sheet. */
  readonly update: Locator;
  /** The update sheet's Update: the run starts. */
  readonly updateRunButton: Locator;
  readonly updateHelp: Locator;
  readonly updateDone: Locator;
  readonly clean: Locator;
  readonly subscriptionsLink: Locator;
  readonly installsLink: Locator;
  readonly foldersLink: Locator;
  readonly addFolder: Locator;
  readonly unmapFolder: Locator;
  readonly noFolders: Locator;
  readonly folder: FolderDetails;
  /** Machines › Mutagen, where the client has the page: the tool's facts and Refresh. */
  readonly mutagenVersion: Locator;
  readonly mutagenDaemon: Locator;
  readonly mutagenRefresh: Locator;
  /** An update's steps in its sheet. */
  readonly updateRun: RunSteps;
  private readonly window: AppWindow;

  constructor(app: TrayClient) {
    this.settings = new SettingsWindow(app);
    this.window = this.settings.window;
    const id = (name: string): Locator => this.window.byId(name);
    this.add = id('machines-add');
    this.remove = id('machines-remove');
    this.rename = id('machines-rename');
    this.nameEditor = id('machine-name');
    this.nameSave = id('machine-name-save');
    this.nameError = id('machine-name-error');
    this.details = id('machine-details');
    this.connection = id('machine-connection');
    this.problem = id('machine-problem');
    this.address = id('machine-address');
    this.key = id('machine-key');
    this.build = id('machine-build');
    this.update = id('machine-update');
    this.updateRunButton = id('machine-update-run');
    this.updateHelp = id('machine-update-help');
    this.updateDone = id('machine-update-done');
    this.clean = id('machine-clean');
    this.subscriptionsLink = id('machine-subscriptions');
    this.installsLink = id('machine-installs');
    this.foldersLink = id('machine-folders');
    this.addFolder = id('folders-add');
    this.unmapFolder = id('folders-unmap');
    this.noFolders = id('folders-empty');
    this.folder = new FolderDetails(this.window);
    this.mutagenVersion = id('mutagen-version');
    this.mutagenDaemon = id('mutagen-daemon');
    this.mutagenRefresh = id('mutagen-refresh');
    this.updateRun = new RunSteps(id('update-sheet'));
  }

  /** Update…, then the sheet's Update: the run starts (the sheet stays open on it). */
  async runUpdate(): Promise<void> {
    await this.update.click();
    await this.settings.sheet.waitOpen('update');
    await this.updateRunButton.click();
  }

  /** Settings… in the tray menu, then Machines. */
  async open(): Promise<this> {
    await this.settings.open('Machines');
    await this.add.waitFor({ state: 'visible' });
    return this;
  }

  /** Back on Machines (from the Folder sync page): the machines table and the selected server's details. */
  async show(): Promise<void> {
    await this.settings.goTo('Machines');
    await this.add.waitFor({ state: 'visible' });
  }

  /**
   * The server's folders with their "+ −": its row selected on Machines, then, where the client keeps the folders on
   * the Folder sync page, its "Folders on …" link.
   */
  async openFolders(machineId: string): Promise<void> {
    await this.selectRow(machineId);
    if ((await this.foldersLink.query())?.visible) await this.foldersLink.click();
    await this.addFolder.waitFor({ state: 'visible' });
  }

  /** Whether this client has the pages under Machines (Folder sync, Mutagen): their rows are in the tree. */
  async hasFolderPages(): Promise<boolean> {
    return (await this.settings.treeRows()).some((row) => row.page === 'Mutagen');
  }

  /** Machines › Mutagen, with its facts read. */
  async openMutagen(): Promise<void> {
    await this.settings.goTo('Mutagen');
    await this.mutagenVersion.waitFor({ state: 'visible', timeoutMs: ROW_TIMEOUT_MS });
  }

  /** The Mutagen page's sessions as shown, top to bottom. */
  mutagenSessions(): Promise<MutagenSessionModel[]> {
    return this.settings.rows<MutagenSessionModel>('mutagen-sessions', 'mutagen-session');
  }

  row(machineId: string): Locator {
    return this.window.byId(`machine:${machineId}`);
  }

  /** Selects a machine's row (a click on its name). */
  async selectRow(machineId: string): Promise<void> {
    await this.row(machineId).byId('name').click();
    await this.row(machineId).waitFor({ match: { 'model.IsSelected': true } });
  }

  /** The machines table's rows as shown, top to bottom. */
  rows(): Promise<MachineRowModel[]> {
    return this.settings.rows<MachineRowModel>('machines-rows', 'machine');
  }

  /** Waits until the machine's row reads that state ("connected", "unreachable"…). */
  async waitForState(machineId: string, state: string, timeoutMs = ROW_TIMEOUT_MS): Promise<void> {
    await this.row(machineId).waitFor({ match: { 'model.State': state }, timeoutMs });
  }

  /** Renames a server in place: a double click on its name, the new name, Enter. */
  async renameTo(machineId: string, name: string): Promise<void> {
    await this.row(machineId).byId('name').click({ taps: 2 });
    await this.nameEditor.fill(name, { submit: true });
  }

  folderRow(localFolder: string): Locator {
    return this.window.byId(`folder:${localFolder}`);
  }

  async selectFolder(localFolder: string): Promise<void> {
    await this.folderRow(localFolder).click();
    await this.folderRow(localFolder).waitFor({ match: { 'model.IsSelected': true } });
  }

  /** The shown server's folders, top to bottom. */
  folderRows(): Promise<FolderRowModel[]> {
    return this.settings.rows<FolderRowModel>('folders-rows', 'folder');
  }

  /** Waits until a folder's row reads a state that passes the test (its text: "in step", "1 conflict"…). */
  async waitForFolderState(localFolder: string, test: (state: string) => boolean,
    timeoutMs = ROW_TIMEOUT_MS): Promise<string> {
    return eventually(async () => {
      const state = (await this.folderRow(localFolder).query())?.model?.State as string | undefined;
      return state !== undefined && test(state) ? state : undefined;
    }, {
      timeoutMs,
      intervalMs: 300,
      message: async () => `The folder's state never passed: ${JSON.stringify(await this.folderRows())}`,
    });
  }
}
