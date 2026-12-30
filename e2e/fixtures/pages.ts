import { CardWindow } from '../pages/card/card-window';
import { FolderReviewWindow } from '../pages/folders/folder-review-window';
import { HistoryWindow } from '../pages/history/history-window';
import { AddMachineWindow } from '../pages/machines/add-machine-window';
import { CleanMachineWindow } from '../pages/machines/clean-form';
import { ServerAccessWindow } from '../pages/machines/server-access-window';
import { ConfigurationsPage } from '../pages/settings/configurations-page';
import { InstallationsPage } from '../pages/settings/installations-page';
import { MachinesPage } from '../pages/settings/machines-page';
import { McpPage } from '../pages/settings/mcp-page';
import { MethodPage } from '../pages/settings/method-page';
import { SettingsWindow } from '../pages/settings/settings-window';
import { SubscriptionsPage } from '../pages/settings/subscriptions-page';
import { AddSubscriptionWindow } from '../pages/subscriptions/add-subscription-window';
import { harnessTest } from './harness';

/**
 * The app's windows and settings pages as page objects bound to the test's app. Each is only a handle: nothing opens
 * until the test calls its `open()` (the card: a click on the tray icon; the settings: the tray menu); the windows of
 * their own (Add subscription, Add machine, Clean, a folder's review, what a server may have) open from the screens that ask for them.
 */
export interface PageFixtures {
  card: CardWindow;
  history: HistoryWindow;
  settings: SettingsWindow;
  installations: InstallationsPage;
  configurations: ConfigurationsPage;
  subscriptions: SubscriptionsPage;
  method: MethodPage;
  mcp: McpPage;
  machines: MachinesPage;
  addMachine: AddMachineWindow;
  addSubscription: AddSubscriptionWindow;
  cleanMachine: CleanMachineWindow;
  folderReview: FolderReviewWindow;
  serverAccess: ServerAccessWindow;
}

export const test = harnessTest.extend<PageFixtures>({
  card: async ({ app }, use) => use(new CardWindow(app)),
  history: async ({ app }, use) => use(new HistoryWindow(app)),
  settings: async ({ app }, use) => use(new SettingsWindow(app)),
  installations: async ({ app }, use) => use(new InstallationsPage(app)),
  configurations: async ({ app }, use) => use(new ConfigurationsPage(app)),
  subscriptions: async ({ app }, use) => use(new SubscriptionsPage(app)),
  method: async ({ app }, use) => use(new MethodPage(app)),
  mcp: async ({ app }, use) => use(new McpPage(app)),
  machines: async ({ app }, use) => use(new MachinesPage(app)),
  addMachine: async ({ app }, use) => use(new AddMachineWindow(app)),
  addSubscription: async ({ app }, use) => use(new AddSubscriptionWindow(app)),
  cleanMachine: async ({ app }, use) => use(new CleanMachineWindow(app)),
  folderReview: async ({ app }, use) => use(new FolderReviewWindow(app)),
  serverAccess: async ({ app }, use) => use(new ServerAccessWindow(app)),
});
