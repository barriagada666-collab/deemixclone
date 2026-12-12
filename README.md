# deemix-gui (`deemixclone`)

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE.txt)
[![GUI release](https://img.shields.io/badge/GUI-v2026.12.17-green.svg)](CHANGELOG.md)
[![.NET release](https://img.shields.io/badge/.NET-v1.3.1-purple.svg)](dotnet/README.md)
[![Node](https://img.shields.io/badge/node-%3E%3D20-brightgreen.svg)](package.json)

An Electron desktop app that wraps `deemix-webui` and the `deemix-js` library
into a single, **zero-dependency** GUI for downloading music from Deezer.

This repository — [`barriagada666-collab/deemixclone`](https://github.com/barriagada666-collab/deemixclone) — is the canonical home of the complete GUI. The upstream
development is mirrored on [GitLab](https://gitlab.com/barriagada666/deemix-gui),
and a .NET 11 / Avalonia replica lives under [`dotnet/`](dotnet/README.md)
with its own `v1.*` releases and CI. The webui is **vendored** under `webui/`,
so no git submodule step is required.

> **Current release:** GUI **v2026.12.17** · .NET replica **v1.3.1**.
> Full history: [CHANGELOG.md](CHANGELOG.md) · [RELEASE_NOTES.md](RELEASE_NOTES.md).

---

## What's new

- **Modern, supported stack:** Electron 45.7, Node 22 (embedded in standalone
  server binaries), TypeScript 5.9, Express 4.22.3, Vue 2.7.16 (final Vue 2,
  native Composition API), Rollup 2.79 + esbuild 0.28, Jest 30, ESLint 8.
- **Security hardened:** no hardcoded session secret, TLS verification
  restored, path traversal fixed, sandboxed Electron renderer with
  navigation/IPC allowlists. See [AUDIT.md](AUDIT.md) and [SECURITY.md](SECURITY.md).
- **Reliability:** crash capture in the Electron main process and embedded
  server, resilient download queue, canonical-URL fallbacks for album/playlist
  links, and the `map_track`/`HREF` crash fixed for every call site.
- **Responsive UI:** sidebar auto-slims, download bar becomes a drawer on
  narrow windows, theme toggles are keyboard accessible.
- **CI on both platforms:** GitHub Actions (`.github/workflows/gui.yml` and
  `net11.yml`) plus GitLab CI (`.gitlab-ci.yml`).

## Downloads (zero-dependency artifacts)

End users need **no Node.js, .NET or Python install** for any of these. Verify
every download against `checksums_sha256.txt` before running it.

| Artifact | Command | Notes |
| --- | --- | --- |
| Standalone server (Linux/Windows/macOS x64+arm64) | `yarn dist-server` | Single binary per platform with Node 22 embedded (`@yao-pkg/pkg`), plus xz-ultra compressed copies. |
| macOS universal app | `yarn dist-mac-universal` | One **x64+arm64 universal** `.app` in an LZMA-compressed (ULFO) DMG, `compression: maximum`. Unsigned — right-click → Open on first launch. |
| Windows portable | `yarn dist-win-portable` | Single portable `.exe` (NSIS LZMA, maximum compression), no installation. Building on macOS/Linux needs Wine for the NSIS stub; the CI Windows job builds it natively. |
| Windows installer / Linux AppImage+deb | `yarn dist` | Standard electron-builder targets. |

A full, version-stamped release set is produced by:

```sh
./scripts/package-release.sh v2026.12.17
```

It writes `release/v2026.12.17/` (universal DMG + ZIP, portable EXE + ZIP,
setup EXE, source ZIP, `checksums_sha256.txt`, and build logs).

## Quick start

```sh
# Production
git clone https://github.com/barriagada666-collab/deemixclone.git . && yarn install-all

# Development
git clone https://github.com/barriagada666-collab/deemixclone.git . && yarn install-all-dev
```

## Running from source

Requirements: **Node >= 20** and **yarn 1.x** (classic — the lockfiles target
it). The webui is included under `webui/` (vendored from deemix-webui, no
submodule step needed).

```sh
yarn install-all        # or yarn install-all-dev for development
yarn start              # Electron app in dev mode
yarn dev                # watch server + webui while developing
```

You can change the default port by setting the environment variable `PORT`
before starting the app.

### Environment variables

| Variable | Purpose |
| --- | --- |
| `PORT` / `DEEMIX_SERVER_PORT` | Server port (default 6595). |
| `DEEMIX_SESSION_SECRET` | Session cookie secret. If unset, a random per-process secret is generated (logins won't survive a restart). |
| `DEEMIX_SINGLE_USER` | `1`/`true` to enable single-user mode (equivalent to `--singleuser`). |
| `DEEMIX_DATA_DIR` | deemix data/config directory override (used by the test suite for isolation). |
| `DEEMIX_LIVE_TESTS=1` | Also run tests that talk to the live Deezer API (needs network; login tests need a real `DEEZER_ARL`). |

## Project layout

| Path | Contents |
| --- | --- |
| `index.js`, `preload.js` | Electron main process and hardened preload bridge. |
| `server/` | Embedded TypeScript/Express deemix server. |
| `webui/` | Vendored Vue 2.7 webui (Rollup + esbuild). |
| `dotnet/` | .NET 11 / Avalonia replica (`v1.*` releases). |
| `scripts/` | Version stamping and release packaging. |
| `build/` | App icons. |

## Building

To build you need git and the repo cloned with `git`. Install dependencies for
all three packages (root, `server`, `webui`) with `yarn install-all-dev`, then
from the root:

```sh
yarn dist              # distributable for the current OS
yarn dist-server       # zero-dependency standalone server binary
yarn dist-mac-universal
yarn dist-win-portable
```

See [BUILD.md](BUILD.md) for the full release procedure.

## Testing

```sh
yarn --cwd server test   # 7 suites · 27 tests pass, 7 live tests skipped
yarn --cwd webui test    # 4 suites · 13 tests pass
yarn --cwd server tsc-check
yarn --cwd server lint
yarn --cwd webui lint
node --check index.js && node --check preload.js
```

Live Deezer tests are opt-in: `DEEMIX_LIVE_TESTS=1 DEEZER_ARL=<your-arl> yarn --cwd server test`.
See [TESTING.md](TESTING.md) and [QA_REPORT.md](QA_REPORT.md).

## Documentation

| Document | Purpose |
| --- | --- |
| [CHANGELOG.md](CHANGELOG.md) | Version-by-version change history. |
| [RELEASE_NOTES.md](RELEASE_NOTES.md) | Current release artifacts and highlights. |
| [INSTALLATION.md](INSTALLATION.md) | End-user install/update/uninstall guide. |
| [BUILD.md](BUILD.md) | Building and packaging from source. |
| [TESTING.md](TESTING.md) | Automated suites and manual smoke checklist. |
| [AUDIT.md](AUDIT.md) | Engineering audit of the 2026 repair baseline. |
| [SECURITY.md](SECURITY.md) | Hardening and vulnerability reporting. |
| [QA_REPORT.md](QA_REPORT.md) | Verification evidence and declared limitations. |
| [dotnet/README.md](dotnet/README.md) | .NET 11 / Avalonia replica guide. |

## Contributing

Before opening a feature request, check whether it is already an open issue.
For pull requests, fork the repo, work on a branch, and run the test suites
above before submitting. Please keep documentation in sync with code changes.

## License

This program is free software: you can redistribute it and/or modify it under
the terms of the GNU General Public License as published by the Free Software
Foundation, either version 3 of the License, or (at your option) any later
version.

This program is distributed in the hope that it will be useful, but WITHOUT
ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS
FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with
this program. If not, see <https://www.gnu.org/licenses/>.
