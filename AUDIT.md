# deemix-gui — audit, repair and modernization (2026-12)

Baseline: last upstream commit `5d447b6` (2022-12-14) + webui submodule
`2d19ccc` (2022-12-14). Everything below was verified by actually installing,
building and running the result on Node 22 (arm64 macOS).

## Baseline state (what was broken)
- Server compiled, but **5 of 6 Jest suites failed to even load**: they
  imported a named `app` export that stopped existing in the `DeemixServer`
  refactor, called `changeAccount` over GET (it is POST), sent the ARL as a
  query param (handler reads the JSON body), and expected a 302 redirect the
  server no longer implements (SPA fallback).
- `got` was imported but **not declared** in any `package.json` (worked only
  via deemix's hoisted transitive copy).
- Stack entirely EOL: Electron 22, Node 14 types / Node 16 pkg targets,
  TypeScript 4.2, Express 4.17.1 (2020), `ws` 7.4, `debug` 2.6.9 (2017),
  ESLint 7, Jest 26, Vue 2.6 + `@vue/composition-api`, Rollup 2.56,
  esbuild 0.12 (no modern arm64 binary), `pkg` 5.8 (archived/unmaintained),
  webui `postcss.config.js` referenced `autoprefixer` without declaring it.

## Security fixes
| # | Issue | Fix |
| --- | --- | --- |
| 1 | Session secret hardcoded in source (`U2hoLCBpdHMgYSBzZWNyZXQh` — literally "Shoo, its a secret!") | `DEEMIX_SESSION_SECRET` env, else random per-process secret + warning; cookie `httpOnly` + `sameSite=lax`; `resave:false` |
| 2 | `rejectUnauthorized:false` on deezer.com and update checks (MITM) | Removed; native `fetch` with TLS verification + 15s timeout (also drops the undeclared `got`) |
| 3 | Path traversal in static fallbacks (`path.join(WEBUI_DIR, req.url…)`) | Resolved path must stay inside `WEBUI_DIR` (403), malformed encodings 400 |
| 4 | Electron: deprecated `new-window`, no navigation policy, `shell.openExternal` unvalidated, implicit webPreferences | `setWindowOpenHandler` (deny + http/https only), `will-navigate` restricted to the local origin, explicit `contextIsolation/sandbox/webSecurity`, IPC sender checks, preload argument validation, single-instance lock |
| 5 | No body size limit, no security headers | 1mb JSON/urlencoded limits, `nosniff`/`DENY` framing/`no-referrer`/CSP |

## Bugs repaired
- `isDeezerAvailable`: `(match)![1]` crashed when Deezer returned no
  `<title>` → optional chaining.
- `parseVersion` returned `NaN` fields for malformed versions; the
  hand-rolled update comparison was rewritten as pure, unit-tested
  `parseVersionString`/`compareVersions` (same semantics).
- Queue/file handling: `unlinkSync` without existence checks crashed
  cancels/restores → `rmSync({force:true})`; `existsSync`+`mkdirSync` races
  → `mkdirSync({recursive:true})`; unknown legacy `__type__` in queue files
  crashed `startQueue`/`restoreQueueFromDisk` → dropped + logged;
  `currentJob` (sometimes the boolean lock `true`) dereferenced unguarded.
- `changeAccount` crashed with an unhandled 500 when called logged-out
  (`deezer-js` dereferences `current_user.language`) → 400 JSON `CA02`,
  plus try/catch JSON 500 `CA03`.
- `--singleuser` was silently ignored: `!!env ?? argv` never reaches `argv`
  (a boolean is never nullish) → proper env/CLI precedence.
- `process.mainModule` (deprecated/unreliable) → direct-execution detection
  via `argv[1]` ending in `/app.js`. (First attempt used
  `require.main === module`, which webpack makes true for the bundle entry —
  found by launching the packaged app: Electron started two servers fighting
  over the port. Fixed and re-verified in both node and Electron modes.)
- Electron 39 incompatibilities found by actually launching the app:
  `electron-context-menu` v4 is ESM (callable is the default export, not the
  module itself) → unwrap `.default` and guard the call so a menu failure can
  never kill the app; listen errors under Electron no longer call
  `process.exit()` (would kill the GUI abruptly) — they only log.
- `index.js`: `let path = await dialog…` shadowed the `path` module; the
  "only one instance" comment had no actual lock; server never closed on quit.
- `paths.ts` assumed a `dist/` layout and resolved the wrong root under
  ts-jest → walks up to the repo root.
- SPA fallback crashed when `index.ejs` was missing → explicit 500 message.
- WebUI lint (new vue rules): 4 missing `v-for` keys (Favorites/Tracklist)
  and an unused catch variable — fixed in source.

## Modernization (latest *compatible* majors, verified by building)
- **Root**: Electron 22→**39.8.10**, electron-builder 23→**26.18.0**,
  `pkg`→**`@yao-pkg/pkg` 6.26.3** (maintained fork) with **Node 22** targets
  (incl. macOS arm64 server binary), `compression: maximum`, DMG format
  ULFO (builder 26 dropped ULMO), universal mac target.
- **Server**: TypeScript 4.2→**5.9**, Express 4.17→**4.22.3**,
  Jest 26→**29.7**, ts-jest 29, ESLint 7→**8.57** + typescript-eslint **8**,
  webpack 5.75→5.113, `ws` 7→8, `uuid` 8→11, `winston` 3.6→3.19,
  `debug` 2→4.4, dotenv 8→16, `deemix`→3.6.14, `deezer-js`→1.3.8,
  nodemon 2→3 (dev), all `@types/*` moved to devDependencies.
  Removed unused deps: `ramda`, `ts-node`, `ts-node-dev`, `dateformat`
  (ESM-only; replaced by native timestamp formatting), `got`
  (replaced by native `fetch`). TS 5 strictness: catch variables annotated
  `any` where the legacy handlers read `.message`/`.errid` off them.
- **WebUI**: Vue 2.6→**2.7.16** (final Vue 2; native Composition API —
  `@vue/composition-api` plugin and its import removed from 13 files),
  vue-router 3.6.5, vue-i18n 8.28.2, esbuild 0.12→**0.25**, Rollup
  2.56→2.79.2 + plugin patches, Jest 27→29, ESLint 8.57 + vue plugin 9,
  `autoprefixer` declared (was relying on a transitive copy), rimraf 5.
  ESLint config is now self-contained (the `@nuxtjs/eslint-config` 6.0
  pins dragged the whole Nuxt 2 stack into both packages).
- **Not done (deliberately)**: Vue 3 / Express 5 / Tailwind ≥2 major
  migrations. They are framework rewrites (router/store/i18n APIs, wildcard
  routing syntax, Tailwind purge→content rename), not upgrades; Vue 2.7 +
  Express 4.22 are the last versions of their lines that keep this codebase
  working unchanged. Flagged here so the next step is a planned rewrite,
  not an accidental breakage.

## Tests
- Server: was 5 suites failing to load / 2 tests passing.
  Now **7/7 suites, 26 tests pass** (7 live-network tests skipped unless
  `DEEMIX_LIVE_TESTS=1`; their URLs/methods/body were repaired). New pure
  unit tests for version parsing/comparison and `normalizePort`; tests run
  isolated in a temp `DEEMIX_DATA_DIR`.
- WebUI: **4/4 suites, 10 tests pass**.
- `tsc --noEmit` (server) clean; ESLint (server) clean; webui ESLint has
  0 errors (only style warnings: the project indents with tabs).
- Smoke-tested the built server and the standalone pkg binary:
  `GET /` 200, `GET /api/connect` OK, traversal → 403, unknown API → JSON.

## Artifacts produced (zero-dependency for the end user)
- `dist/deemix-server-{linux-x64,win-x64.exe,macos-x64,macos-arm64}`
  (Node 22 embedded via `@yao-pkg/pkg`) + `.xz -9e` compressed copies.
- `dist/deemix-gui-mac-universal.dmg` — universal x64+arm64 `.app`
  (verified with `lipo`: `x86_64 arm64`), ULFO + maximum compression, unsigned.
- `dist/deemix-gui-portable.exe` — Windows portable (NSIS LZMA maximum).
- `.gitlab-ci.yml` builds all of the above in CI (server binaries
  cross-compiled from Linux; Windows portable on a Windows runner; macOS
  universal on a self-hosted `macos` runner).

## Spotify API + secret audit (2026-12-16 follow-up)

Verified live against the Spotify Web API with real client credentials:
token grant, `getPlaylist`/`getPlaylistTracks` (incl. a 120-track playlist
paged in full), `getTrack`, `getAlbum`, `getUserPlaylists` and search all
work through the client-credentials flow the deemix plugin uses. A removed
playlist now returns a structured UI error instead of a hanging request.

Repaired:
- `DeemixApp.saveSettings` merges partial `spotifySettings` payloads: an
  empty payload used to set clientId/clientSecret to undefined (Spotify
  disabled, secret and `fallbackSearch` erased from `config.json`).
- `clientSecret` and the SDK access token are stripped for non-loopback
  clients in `/api/connect`, `/api/getSettings` and the `updateSettings`
  websocket broadcast (per-client filtering).
- Spotify `config.json` is chmod 600.
- Spotify SDK failures in `getTracklist`/`getUserSpotifyPlaylists` are
  caught (Express 4 does not catch async rejections) and paging is shared
  (`spotdl/spotify.ts pageAll`).

New feature: hybrid Spotify downloader (`server/src/spotdl/`) with a native
yt-dlp + ffmpeg engine and spotDL when installed; UI in the existing Spotify
playlist page and settings. Tested live on macOS: both engines downloaded
"November Rain" (metadata verified with ffprobe). Server tests: 11 suites /
78 passing.

## Known remaining legacy (upstream, untouched on purpose)
- `deemix` 3.6.x / `deezer-js` 1.3.8 are the latest published of their
  lines; queue/settings on-disk formats were **not** changed, so existing
  user data/config remains compatible.
- `electron-window-state-manager` 0.3.2 is unmaintained upstream but is a
  tiny JSON state helper with no native code; kept to avoid behavior change.

