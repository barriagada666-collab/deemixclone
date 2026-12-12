# Release notes — deemix-gui v2026.12.17

The complete GUI (Electron app with embedded deemix server + vendored webui),
modernized and repaired. This is the current GUI release; the .NET 11 /
Avalonia replica is documented separately in [dotnet/README.md](dotnet/README.md)
(current version **v1.3.1**).

Source: [barriagada666-collab/deemixclone](https://github.com/barriagada666-collab/deemixclone)
· Full change history: [CHANGELOG.md](CHANGELOG.md)
· Engineering report: [AUDIT.md](AUDIT.md) · [QA_REPORT.md](QA_REPORT.md)

## Downloads (zero-dependency: no Node/.NET runtime install needed)

All artifacts are stamped with the same tag and published with
`checksums_sha256.txt`. **Verify the checksum before running anything.**

| Artifact | Use |
| --- | --- |
| `deemix-gui_v2026.12.17_MACOS_UNIVERSAL.dmg` / `.zip` | Apple Silicon + Intel (`x86_64 arm64`); unsigned — right-click → Open on first launch. |
| `deemix-gui_v2026.12.17_WINDOWS_PORTABLE.exe` + `..._WINDOWS_PORTABLE_ZERO_DEPENDENCIES.zip` | Run from any folder, no installation, no admin rights. |
| `deemix-gui_v2026.12.17_WINDOWS_SETUP_ZERO_DEPENDENCIES.exe` | NSIS installer (per-user, silent `/S` supported). |
| `deemix-gui_v2026.12.17_SOURCE.zip` | Source of this release (GUI + webui). |
| `checksums_sha256.txt` | SHA256 for every file above. |

Verify with `shasum -a 256 -c checksums_sha256.txt` (macOS/Linux) or
`certutil -hashfile <file> SHA256` (Windows).

## Highlights

- **Modern, supported stack:** Electron 45.7 (up from 39.8.10), Node 22
  packaging, TypeScript 5.9, Express 4.22.3, Vue 2.7.16 webui, Rollup 2.79 +
  esbuild 0.28, Jest 30, ESLint 8.
- **Security:** hardcoded session secret removed, TLS verification restored,
  path traversal fixed, Electron renderer hardened (sandbox, navigation and
  IPC allowlists).
- **Reliability:** crash capture in the Electron main process and embedded
  server; queue survives per-item failures; atomic queue writes; poisoned
  queue files no longer block startup.
- **Download fixes:** canonical Deezer URL fallbacks for albums/playlists
  with no `link`, and the deezer-js `map_track` / `HREF` crash patched at
  every call site (album and playlist downloads no longer abort).
- **UI fixes:** sidebar/search stack repaired for Vue 2.7, keyboard-accessible
  theme toggles, responsive sidebar/download bar, readable queue error toasts.
- **Tests:** 7/7 server suites (27 pass, 7 live tests opt-in) + 4/4 webui
  suites (13 pass); strict `tsc` and ESLint clean.

## Recent changes in this release line

- **v2026.12.17** — HREF/`map_track` crash fix; About page links point to the
  owner's GitHub/GitLab/webui repos; webui 1.10.0 with 7 new download-link tests.
- **v2026.12.16** — album/playlist download-link repair; error capture with
  `release/<tag>/build.log` and `BUILD_ERROR.log` on packaging failures.
- **v2026.12.15** — dependency refresh (Electron 39 → 45, Jest 30, esbuild
  0.28, Express 4.22.3); `uuid` replaced by native `crypto.randomUUID()`.
- **v2026.12.14** — orphan code/dependency cleanup; per-user API routes hardened.
- **v2026.12.13** — version alignment across GitHub/GitLab, CI and docs.
- **v2026.12.12 → v2026.12.9** — responsive/visual fixes, sidebar and
  navigation repairs, CDP-driven UI verification.
- **v2026.12.8** — the original 2026 modernization baseline (see AUDIT.md).

## Limitations (declared, not hidden)

- macOS and Windows binaries are **unsigned** (no certificates available);
  SmartScreen/Gatekeeper warnings are expected.
- Artifacts in `release/` are built on macOS with electron-builder's bundled
  NSIS/7-Zip. Execution on a clean Windows machine is not verified here — see
  [QA_REPORT.md](QA_REPORT.md). GitHub Actions builds Windows artifacts natively
  on a Windows runner for tag pushes.
- Internet access to deezer.com is required for the app's features (it is a
  Deezer download client); "zero dependencies" refers to local runtimes and
  frameworks only.
- Live Deezer login/download flows are not covered by the default test run
  (`DEEMIX_LIVE_TESTS=1` with a real `DEEZER_ARL` is required).
