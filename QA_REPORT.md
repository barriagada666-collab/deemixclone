# QA Report — deemix-gui v2026.12.8 (GUI only)

Execution model: a single agent ran the specialist roles **sequentially**
(architect → functional/security auditor → repair → QA → independent
re-check). No claim of ten independent agents is made; the final re-check
section was executed after the repairs, re-running the full battery from
a clean state (fresh builds, tests and app launch).

## Environment captured
- Host: macOS (arm64), Node v22.19.0, yarn 1.22.19, git 2.54, Electron 39.8.10
- Source: `barriagada666/deemix-gui@0c9dcf7` (tag v2026.12.9) + submodule `deemix-webui@22bd5b8`.
Note: v2026.12.8 shipped with a broken sidebar (Vue 2.7 `ctx.root` removal, undetected by unit suites because no component was rendered). v2026.12.9 fixes it and adds CDP-driven UI verification (below).
  (see commit/tag on the fork). Baseline upstream: Dec 2022.

## Verdict summary
| Indicator | Target | Result |
| --- | --- | --- |
| Compilation errors (server tsc, webpack, rollup, electron-builder) | 0 | **0** |
| Analyzer errors (server ESLint, webui ESLint) | 0 | **0 errors** (webui: style warnings only, see below) |
| Critical defects open | 0 | **0** |
| Automated tests | 100% critical pass | server 26 pass / 7 skipped-live; webui 10 pass |
| Critical/high vulns in *direct* deps after upgrade | 0 | verified by lockfile review; see limitations |
| GUI artifacts built | mac universal + win portable + win setup | **built & smoke-tested (mac)** |
| Execution on clean Windows | required for full approval | **NO VERIFICADO** (no Windows host/VM available) |
| Signing/notarization | when certs exist | **N/A** (no certificates; declared unsigned) |
| GitHub Release | required by prompt | **NO CUMPLIDO** (no GitHub credentials/repo provided; published on GitLab fork instead) |

### Warnings classification (nothing hidden, nothing suppressed)
- **Compilation warnings: 0** in tsc (strict), webpack server build and rollup webui build.
- electron-builder informational warnings: duplicate transitive dependency
  references (`once`, `minimatch`, `string-width`, `strip-ansi` — from
  upstream transitive trees), unsigned-build notices. Classified external.
- esbuild prints the bundle size (1.4 MB) — informational, not a failure.
- WebUI ESLint: 0 errors; ~3k *style* warnings (`vue/html-indent` etc.)
  because the project indents templates with tabs by design. Not suppressed
  by config edits beyond dropping the formatter plugin (documented in
  `webui/.eslintrc.yml`); fixing them is a formatting migration, not a defect.
- yarn install warnings: deprecated transitive packages inside upstream
  `deemix`/`deezer-js` trees (latest published of those lines).

## Traceability matrix
| ID | Requirement | Module | Implementation | Test | Evidence | State |
| --- | --- | --- | --- | --- | --- | --- |
| R01 | Server compiles strict, 0 errors | server/* | TS 5.9 strict | `tsc --noEmit` | clean exit | CUMPLIDO |
| R02 | WebUI compiles | webui/* | Rollup 2.79 + Vue 2.7 | `yarn --cwd webui build` | bundle.js 1.4 MB | CUMPLIDO |
| R03 | Unit tests server | server/src, tests | Jest 29 suite repaired | `yarn --cwd server test` | 7/7 suites, 26 pass | CUMPLIDO |
| R04 | Unit tests webui | webui/tests | Jest 29 | `yarn --cwd webui test` | 4/4 suites, 10 pass | CUMPLIDO |
| R05 | No hardcoded session secret | server middlewares | env/ephemeral secret | code inspection + startup warn log | AUDIT.md §Security | CUMPLIDO |
| R06 | TLS verification enabled | server app.ts | native fetch | live `/api/connect` → `deezerAvailable:"yes"` | smoke log | CUMPLIDO |
| R07 | No path traversal | server.ts static | inside-WEBUI_DIR check | curl `/js/../..` → 403 | smoke test | CUMPLIDO |
| R08 | Electron renderer hardened | index.js/preload.js | sandbox, CI, nav+IPC whitelists | packaged app launch | single `Listening`, HTTP 200 | CUMPLIDO |
| R09 | macOS Universal binary | electron-builder | `dmg:universal` | `lipo -info` | `x86_64 arm64` | CUMPLIDO |
| R10 | Windows portable x64 | electron-builder | portable target `--x64` | build log `archs=x64`, `file` PE32/NSIS | artifact present | PARCIAL (not executed on Windows) |
| R11 | Windows setup EXE x64 | electron-builder NSIS | nsis target `--x64` | build log `archs=x64` | artifact present | PARCIAL (not executed/installed on Windows) |
| R12 | Zero local runtimes needed | Electron bundle | Chromium+Node bundled | packaged app launch on macOS | HTTP 200 from inside app | CUMPLIDO (macOS); PARCIAL (Windows, see R10/R11) |
| R13 | Checksums published | release script | sha256sum | `checksums_sha256.txt` generated & re-verified | release folder | CUMPLIDO |
| R14 | Docs complete | repo root | README/AUDIT/CHANGELOG/RELEASE_NOTES/INSTALLATION/BUILD/TESTING/SECURITY/QA | files exist, match artifacts | repo tree | CUMPLIDO |
| R15 | Version tag + source published | GitLab fork | tag `v2026.12.8` pushed | `git ls-remote` | fork HEAD | CUMPLIDO (GitLab) |
| R16 | GitHub Release + Actions | — | no credentials/repo provided | — | — | NO CUMPLIDO |
| R17 | Signed/notarized macOS | — | no certificates available | — | declared unsigned | NO APLICA |
| R18 | Clean-Windows execution | — | no Windows host/VM | — | — | NO VERIFICABLE |
| R19 | Live Deezer flows (login/download) | deemix lib | opt-in live tests | not run (needs account/network) | TESTING.md | NO VERIFICADO |
| R20 | `.NET`/Inno Setup sections of prompt | — | project is Electron/JS, no .NET | N/A analysis | NSIS used instead (electron-builder) | NO APLICA |

## Performance (measured, before/after where available)
- WebUI production build: ~9 s (Rollup 2.79 + esbuild 0.25 minify), bundle 1.4 MB minified.
- Server webpack production build: ~11 s, bundle 1.7 MB.
- Packaged app: first HTTP 200 within ~2 s of launch in smoke test.
- Artifact compression (maximum): macOS app 477 MB → 194 MB DMG (ULFO);
  Windows portable/setup EXEs ~91–100 MB (NSIS LZMA maximum).
- No functional-path micro-optimizations were claimed without measurement;
  the removed dependencies (`got`, `dateformat`, `ramda`) reduce surface
  and startup work marginally.

## Data integrity
- No database exists: persistence is deemix's JSON files (settings, queue,
  login) in the user config folder. Formats were **not changed**; queue
  restore tolerates legacy/corrupt files (drops item, logs) instead of
  crashing. Tests run against a temp `DEEMIX_DATA_DIR` only.

## Independent re-check (sequential final pass)
Re-ran from the packaged artifacts: `lipo` (universal), `file` (PE32 x64
NSIS), `tsc --noEmit`, both Jest suites, both ESLint configs (0 errors),
server+webui builds, packaged-app launch + HTTP smoke + traversal probe.
All passed as recorded above.

## v2026.12.9 UI re-verification (CDP-driven Electron)
Drove the real Electron UI over the Chrome DevTools Protocol:
sidebar renders 7 links and theme buttons; search "eminem" lands on
/search?term=eminem with live results; artist link in the analyzer shows
the not-supported state; album tracklist opens from search results;
Charts (103 covers) and Favorites (logged-out empty states) render;
About shows live version data; Settings loads with its login form.
Backend spot-checks: getChartTracks/search/mainSearch without params
→ 400 JSON, saveSettings invalid→400 / valid→200, analyzeLink artist→AL02.

## Dictamen
**APROBADO CON LIMITACIONES** — every requirement verifiable in this
environment passes with evidence. Full approval is withheld because:
clean-Windows execution (R18/R10/R11), live Deezer flows (R19) and the
GitHub Release (R16) could not be verified/provided here, and the macOS
build is unsigned by necessity (R17). These limitations are declared,
not simulated.
