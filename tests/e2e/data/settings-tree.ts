import { isMac, isWindows } from '../helpers/paths';

/**
 * The settings tree's pages on this OS, in order (SettingsTree): Windows has Windows Terminal and the keyboard
 * shortcuts, Linux its terminal app, macOS neither.
 */
export const SETTINGS_TREE: readonly string[] = [
  'Appearance', 'Language', 'Tiles', 'System',
  'Agents', 'Subscriptions', 'Versions', 'Configurations',
  'Launch', 'Folders', ...(isWindows ? ['Terminal'] : isMac ? [] : ['TerminalApp']),
  'History', ...(isWindows ? ['Shortcuts'] : []),
];
