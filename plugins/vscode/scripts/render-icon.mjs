// Renders the app's icon (assets/appicon.svg at the repository root) into media/icon.png, the extension's icon in the
// Extensions view and on its Details page: `npm run render-icon`. resvg is a self-contained renderer (prebuilt
// binaries per OS, no system libraries), so the PNG comes out the same on every host. Run it again when the app's icon
// changes.
import { Resvg } from '@resvg/resvg-js';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const SIZE = 256;
const here = path.dirname(fileURLToPath(import.meta.url));
const source = path.resolve(here, '..', '..', '..', 'assets', 'appicon.svg');
const target = path.resolve(here, '..', 'media', 'icon.png');

const svg = fs.readFileSync(source, 'utf8');
const png = new Resvg(svg, { fitTo: { mode: 'width', value: SIZE }, background: 'rgba(0, 0, 0, 0)' }).render();
if (png.width !== SIZE || png.height !== SIZE) throw new Error(`Expected ${SIZE}x${SIZE}, got ${png.width}x${png.height}.`);

fs.mkdirSync(path.dirname(target), { recursive: true });
fs.writeFileSync(target, png.asPng());
console.log(`Wrote ${path.relative(process.cwd(), target)} (${png.width}x${png.height}) from ${path.relative(process.cwd(), source)}.`);
