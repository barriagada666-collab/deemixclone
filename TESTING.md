# Testing — deemix-gui

Automated suites (all run offline by default; tests are isolated in a
temporary `DEEMIX_DATA_DIR`, your real queue/settings are never touched):

```sh
yarn --cwd server test        # Jest 30 · 7 suites · 27 tests pass, 7 skipped
yarn --cwd server tsc-check   # strict TypeScript: 0 errors
yarn --cwd server lint        # ESLint 8 (errors: 0)
yarn --cwd webui test         # Jest 30 · 4 suites · 13 tests pass
yarn --cwd webui lint         # ESLint 8 · errors: 0 (style warnings only)
node --check index.js && node --check preload.js
```

Live Deezer tests (album search, analyzeLink happy paths, real ARL login)
are **opt-in** because they depend on deezer.com availability and a real
account:

```sh
DEEMIX_LIVE_TESTS=1 DEEZER_ARL=<your-arl> yarn --cwd server test
```

## Manual smoke checklist (v2026.12.8 baseline; CDP UI verification added in v2026.12.9)
- Embedded server: `GET /` → 200; `GET /api/connect` → JSON with
  `deezerAvailable:"yes"`; unknown `/api/*` → JSON error; traversal
  `/js/../../package.json` → 403.
- Packaged macOS app: launches, single `Listening on 127.0.0.1:6595`,
  renderer loads the UI, no unhandled errors in log.
- Architecture: `lipo -info` on the macOS binary shows `x86_64 arm64`;
  Windows EXEs report `archs=x64` at build time and PE32/NSIS via `file`.

## Not covered automatically
- Windows artifacts executing on clean Windows (no Windows machine/VM in the
  build environment) — marked NO VERIFICADO in QA_REPORT.md, not claimed.
- Real Deezer download flows (require a logged-in account + network).
- macOS Gatekeeper/notarization (unsigned build; no certificates).
