# deemix-gui
An electron app that wraps deemix-webui and lets you use the deemix-js library.

> **This GitHub repository is the home of the complete GUI.** (Canonical
> development also lives on GitLab at
> [barriagada666/deemix-gui](https://gitlab.com/barriagada666/deemix-gui);
> this copy is kept in sync.) The former .NET 11 / Avalonia rewrite of this
> same project is preserved intact under [`dotnet/`](dotnet/README.md) and
> keeps its own CI (`net11.yml`) and `v1.*` releases; the GUI (Electron)
> lives at the repository root with `v2026.*` releases. The webui is
> vendored under `webui/` (no git submodule needed any more).

Modernized (2026): Electron 39, Node 22, TypeScript 5.9, Express 4.22,
Vue 2.7 (latest Vue 2 release, with native Composition API), Rollup 2.79 +
esbuild 0.25, Jest 29, ESLint 8. See [AUDIT.md](AUDIT.md) for the full
audit (bugs fixed, security fixes, dependency upgrades and verification),
and [CHANGELOG.md](CHANGELOG.md) / [RELEASE_NOTES.md](RELEASE_NOTES.md) /
[INSTALLATION.md](INSTALLATION.md) / [BUILD.md](BUILD.md) /
[TESTING.md](TESTING.md) / [SECURITY.md](SECURITY.md) /
[QA_REPORT.md](QA_REPORT.md) for the v2026.12.8 GUI release documentation.
`./scripts/package-release.sh v2026.12.8` rebuilds the complete GUI
release set (macOS universal DMG/ZIP, Windows portable + setup EXE,
source ZIP, checksums) under `release/`.

## Downloads (zero-dependency artifacts)
End users need **no Node.js install** for any of these:

| Artifact | Command | Notes |
| --- | --- | --- |
| Standalone server (Linux/Windows/macOS) | `yarn dist-server` | Single binary per platform with Node 22 embedded (`@yao-pkg/pkg`), plus xz-ultra compressed copies. |
| macOS universal app | `yarn dist-mac-universal` | One **x64+arm64 universal** `.app` in an LZMA-compressed (ULFO) DMG, built with `compression: maximum`. Unsigned (right-click → Open on first launch). |
| Windows portable | `yarn dist-win-portable` | Single portable `.exe` (NSIS LZMA, maximum compression), no installation. Building on macOS/Linux needs Wine for the NSIS stub; the GitLab CI windows job builds it without Wine. |
| Windows installer / Linux AppImage+deb | `yarn dist` | Standard electron-builder targets. |

CI builds all of the above: `.gitlab-ci.yml` on GitLab (cross-compiled
server binaries from Linux, Electron Linux, Windows portable on a Windows
runner, macOS universal DMG on a self-hosted `macos` runner) and
`.github/workflows/gui.yml` here on GitHub (tests on Linux, Windows
portable+setup and macOS universal DMG on tags `v2026.*`).

## Running from source
You need Node **>= 20** and yarn 1.x. Using `yarn` classic is recommended
(it is what the lockfiles are for).

The webui is included in this repository under `webui/` (vendored from
deemix-webui — no submodule step needed). Upstream GitLab layout keeps it
as a submodule; everything else is identical.

Install the dependencies using `yarn install-all` for production.
Install the dependencies using `yarn install-all-dev` for development.
Then you should be able to run the app with `yarn start`.
If you want to further develop deemix-gui and propose a PR, use `yarn dev`

Commands for easy setup:

```sh
# Production
git clone https://github.com/barriagada666-collab/deemixclone.git . && yarn install-all
# Development
git clone https://github.com/barriagada666-collab/deemixclone.git . && yarn install-all-dev
```

You can change the default port by setting the environment variable `PORT` to any other number before starting the app.

### Environment variables
| Variable | Purpose |
| --- | --- |
| `PORT` / `DEEMIX_SERVER_PORT` | Server port (default 6595) |
| `DEEMIX_SESSION_SECRET` | Session cookie secret. If unset, a random per-process secret is generated (logins won't survive a restart). |
| `DEEMIX_SINGLE_USER` | `1`/`true` to enable single-user mode (equivalent to `--singleuser`) |
| `DEEMIX_DATA_DIR` | deemix data/config directory override (used by the test suite for isolation) |
| `DEEMIX_LIVE_TESTS=1` | Also run tests that talk to the live Deezer API (needs network; login tests need a real `DEEZER_ARL`) |

## Building the app
To build the app you need to have git installed and the repo cloned with `git`.
Make sure you've installed the dependencies for all packages (the root folder, `server` and `webui`).
Then from the root folder run `yarn dist` to make a distributable package for your current OS or `yarn dist-server` to make an executable for only the server (zero-dependency, Node embedded).

## Testing
```sh
yarn --cwd server test   # 7 suites (live Deezer tests are opt-in, see above)
yarn --cwd webui test    # 4 suites
yarn --cwd server lint && yarn --cwd server tsc-check
```

## Feature requests
Before asking for a feature make sure it isn't an already open issue on the repo

# License
This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program. If not, see <https://www.gnu.org/licenses/>.
