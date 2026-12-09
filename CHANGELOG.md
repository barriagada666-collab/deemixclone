# Changelog

## v2026.12.8 — 2026-12-08 (GUI modernization release)

First modernized release of the complete deemix-gui application.
Last upstream release baseline: commits of 2022-12-14 (`5d447b6` gui,
`2d19ccc` webui). Full detail: [AUDIT.md](AUDIT.md).

### Changed (GUI stack)
- Electron 22 → 39.8.10; electron-builder 23 → 26.18; Node 22 packaging
  (`@yao-pkg/pkg` replaces archived `pkg`).
- WebUI: Vue 2.7.16 (native Composition API, `@vue/composition-api` removed),
  esbuild 0.25, Rollup 2.79, Jest 29, ESLint 8.57.
- Embedded server: TypeScript 5.9, Express 4.22, Jest 29, webpack 5.113,
  native `fetch` instead of the undeclared `got`.

### Fixed
- Test suite did not load (5/6 suites): repaired harness, routes, methods
  and payloads; live-network tests are now opt-in (`DEEMIX_LIVE_TESTS=1`).
- Session secret was hardcoded in source → env/ephemeral secret, secure cookie flags.
- TLS verification had been disabled (`rejectUnauthorized:false`) → restored.
- Path traversal in static file serving → confined to the webui folder (403).
- Electron `new-window` (removed API) → `setWindowOpenHandler`; navigation
  restricted to the local origin; `electron-context-menu` v4 ESM interop.
- `--singleuser` silently ignored; queue-file crash guards; `changeAccount`
  no longer crashes logged-out; packaged-app double-listen fixed.
- Missing `v-for` keys; unused dependencies removed (`ramda`, `ts-node*`,
  `dateformat`); undeclared `autoprefixer` now declared.

### Artifacts (GUI only, zero-dependency for the end user)
- macOS Universal (x64+arm64) DMG + ZIP
- Windows portable EXE + ZIP (x64)
- Windows setup EXE (NSIS, x64, autocontenido)
- Source ZIP + `checksums_sha256.txt`

### Known limitations
- macOS build is unsigned/not notarized (no certificates available).
- Windows artifacts were built on macOS; execution on a clean Windows
  machine was not verifiable in this environment (see QA_REPORT.md).
