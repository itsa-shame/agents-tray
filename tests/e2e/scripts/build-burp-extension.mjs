// Builds the Burp recorder extension (tests/e2e/record/burp) in a throwaway JDK container, so the machine needs Docker,
// not a JDK: the JAR lands in tests/e2e/record/burp/build/agents-tray-recorder.jar.
import { spawnSync } from 'node:child_process';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';

const folder = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', 'record', 'burp');
const args = ['run', '--rm', '-v', `${folder}:/work`, '-w', '/work', 'eclipse-temurin:21-jdk', 'sh', './build.sh'];
console.log(`[build-burp-extension] docker ${args.join(' ')}`);
const result = spawnSync('docker', args, { stdio: 'inherit', env: { ...process.env, MSYS_NO_PATHCONV: '1' } });
if (result.error) throw result.error;
process.exit(result.status ?? 1);
