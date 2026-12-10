import { CardWindow } from '../pages/card/card-window';
import { HistoryWindow } from '../pages/history/history-window';
import { ConfigurationsPage } from '../pages/settings/configurations-page';
import { InstallationsPage } from '../pages/settings/installations-page';
import { MethodPage } from '../pages/settings/method-page';
import { SettingsWindow } from '../pages/settings/settings-window';
import { SubscriptionsPage } from '../pages/settings/subscriptions-page';
import { harnessTest } from './harness';

/**
 * The app's windows and settings pages as page objects bound to the test's app. Each is only a handle: nothing opens
 * until the test calls its `open()` (the card: a click on the tray icon; the settings: the tray menu).
 */
export interface PageFixtures {
  card: CardWindow;
  history: HistoryWindow;
  settings: SettingsWindow;
  installations: InstallationsPage;
  configurations: ConfigurationsPage;
  subscriptions: SubscriptionsPage;
  method: MethodPage;
}

export const test = harnessTest.extend<PageFixtures>({
  card: async ({ app }, use) => use(new CardWindow(app)),
  history: async ({ app }, use) => use(new HistoryWindow(app)),
  settings: async ({ app }, use) => use(new SettingsWindow(app)),
  installations: async ({ app }, use) => use(new InstallationsPage(app)),
  configurations: async ({ app }, use) => use(new ConfigurationsPage(app)),
  subscriptions: async ({ app }, use) => use(new SubscriptionsPage(app)),
  method: async ({ app }, use) => use(new MethodPage(app)),
});
