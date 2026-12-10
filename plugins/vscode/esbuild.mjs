// Bundles the extension into one file, dist/extension.js, that VS Code loads (package.json "main").
// `vscode` is provided by the extension host; the engine floor (1.85) runs Node 18.
import * as esbuild from 'esbuild';

await esbuild.build({
  entryPoints: ['src/extension.ts'],
  outfile: 'dist/extension.js',
  bundle: true,
  format: 'cjs',
  platform: 'node',
  target: 'node18',
  external: ['vscode'],
  sourcemap: false,
  minify: false,
  logLevel: 'info',
});
