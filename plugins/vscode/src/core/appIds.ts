/** The launch method code (LaunchApp id) of each VS Code build, by the build's `vscode.env.appName`. */
const APP_IDS: ReadonlyMap<string, string> = new Map([
  ['Visual Studio Code', 'vscode'],
  ['Visual Studio Code - Insiders', 'vscode-insiders'],
  ['VSCodium', 'vscodium'],
  ['Cursor', 'cursor'],
]);

/** The code this build answers to, or undefined for a build the tray does not launch (the extension stays idle). */
export function appIdFor(appName: string): string | undefined {
  return APP_IDS.get(appName);
}
