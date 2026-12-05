import { publishedVersions, type Backends } from '../lib/net/backends';
import type { EmulatorBuilds } from '../lib/net/emulatorBuilds';
import { bytes, json, text, type NetReply, type NetRequest, type NetRoute } from '../lib/net/types';
import { codexReleaseZip, installerManifest, WINGET_PACKAGES } from './winget';

const AGY_WINGET = 'Google.AntigravityCLI';
const AGY_FOLDER = 'manifests/g/Google/AntigravityCLI';

/**
 * GitHub as the app and WinGet reach it: Codex's release tags (`api.github.com/repos/openai/codex/git/matching-refs/
 * tags/rust-v`, the versions page's Codex list) and its release assets (`github.com/openai/codex/releases/download/
 * rust-v<v>/codex-<target>.exe.zip`, WinGet's installer); winget-pkgs' folder of the Antigravity CLI (the contents
 * listing, one folder per version) and each version's installer manifest on raw.githubusercontent.com, which the
 * versions page reads for agy's older builds. Codex's own latest-release check is the agent's, in openai.ts.
 */
export function gitHubRoutes(backends: () => Backends, builds: EmulatorBuilds): NetRoute {
  return (request: NetRequest): NetReply | null => {
    const { host, path, method } = request;
    if (method !== 'GET') return null;

    if (host === 'api.github.com' && path === '/repos/openai/codex/git/matching-refs/tags/rust-v') {
      const versions = publishedVersions(backends().codex);
      // A pre-release tag, as the real list has them: the page offers releases only.
      const tags = [...versions, `${versions[0].replace(/\.\d+$/, (patch) => `.${Number(patch.slice(1)) + 1}`)}-alpha.1`];
      return json(tags.map((tag) => ({
        ref: `refs/tags/rust-v${tag}`,
        node_id: `REF_${Buffer.from(tag).toString('hex')}`,
        url: `https://api.github.com/repos/openai/codex/git/refs/tags/rust-v${tag}`,
        object: { sha: Buffer.from(tag).toString('hex').padEnd(40, '0').slice(0, 40), type: 'commit' },
      })));
    }

    if (host === 'api.github.com' && path === `/repos/microsoft/winget-pkgs/contents/${AGY_FOLDER}`) {
      return json(publishedVersions(backends().agy).map((version) => ({
        name: version,
        path: `${AGY_FOLDER}/${version}`,
        type: 'dir',
        size: 0,
        url: `https://api.github.com/repos/microsoft/winget-pkgs/contents/${AGY_FOLDER}/${version}?ref=master`,
      })));
    }

    const installer = new RegExp(`^/microsoft/winget-pkgs/master/${AGY_FOLDER}/([^/]+)/${AGY_WINGET}\\.installer\\.yaml$`)
      .exec(path);
    if (host === 'raw.githubusercontent.com' && installer) {
      const pkg = WINGET_PACKAGES.find((candidate) => candidate.id === AGY_WINGET)!;
      if (!pkg.versions(backends()).includes(installer[1])) return text('404: Not Found', 404);
      return text(installerManifest(pkg, installer[1], builds));
    }

    const asset = /^\/openai\/codex\/releases\/download\/rust-v([^/]+)\/codex-([a-z0-9_-]+)\.exe\.zip$/.exec(path);
    if (host === 'github.com' && asset) {
      if (!publishedVersions(backends().codex).includes(asset[1])) return text('Not Found', 404);
      return bytes(codexReleaseZip(asset[1], asset[2], builds), 'application/zip');
    }
    return null;
  };
}
