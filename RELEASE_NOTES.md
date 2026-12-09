# Release notes — deemix-gui v2026.12.8

The complete GUI (Electron app with embedded deemix server + webui),
modernized and repaired. See CHANGELOG.md for the full change list and
AUDIT.md for the engineering report.

## Downloads (zero-dependency: no Node/runtime install needed)
- `deemix-gui_v2026.12.8_MACOS_UNIVERSAL.dmg` / `.zip` — Apple Silicon + Intel, unsigned (right-click → Open first launch).
- `deemix-gui_v2026.12.8_WINDOWS_PORTABLE.exe` + `..._WINDOWS_PORTABLE_ZERO_DEPENDENCIES.zip` — run from any folder.
- `deemix-gui_v2026.12.8_WINDOWS_SETUP_ZERO_DEPENDENCIES.exe` — NSIS installer (per-user, silent `/S` supported).
- `deemix-gui_v2026.12.8_SOURCE.zip` — source of this release (gui + webui).
- `checksums_sha256.txt` — SHA256 for every file above. **Verify before running.**

## Highlights
- Electron 39, Node 22 packaging, TS 5.9, Express 4.22, Vue 2.7 webui.
- Security: hardcoded session secret removed, TLS verification restored,
  path traversal fixed, Electron renderer hardened.
- Test suite repaired: 7/7 server suites + 4/4 webui suites green.

## Limitations (declared, not hidden)
- Unsigned macOS/Windows binaries (no certificates available).
- Windows artifacts built on macOS and not executed on a clean Windows
  system in this environment — see QA_REPORT.md before deploying broadly.
- Internet access to deezer.com is required for the app's features
  (it is a Deezer download client); "zero dependencies" refers to local
  runtimes/frameworks only.
