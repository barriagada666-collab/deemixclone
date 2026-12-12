# Installation — deemix-gui (GUI only, zero-dependency)

"Zero dependencies" means: **no Node.js, Python, .NET or any runtime/framework
needs to be installed first.** The Electron app bundles its own Chromium +
Node runtime; the embedded deemix server and webui run inside it.
The app still needs internet access to reach deezer.com (its service),
exactly like upstream deemix-gui.

Verify every download against `checksums_sha256.txt` (`shasum -a 256 -c` on
macOS/Linux, `certutil -hashfile <file> SHA256` on Windows).

## macOS (Universal: Apple Silicon + Intel)
1. Download `deemix-gui_v2026.12.17_MACOS_UNIVERSAL.dmg` (or the `.zip`).
2. Open the DMG and drag `deemix-gui.app` to Applications — or unzip and do the same.
3. This build is **unsigned** (no Developer ID certificate was available):
   first launch via right-click → **Open** → **Open** to bypass Gatekeeper.
4. Data (settings, queue, logs) lives in the standard deemix config folder
   (`~/Library/Application Support/deemix` via the deemix library paths).

## Windows x64 — portable (no installation)
- `..._WINDOWS_PORTABLE.exe`: run it directly; it extracts itself and runs
  from any folder (USB stays included). No admin rights required.
- `..._WINDOWS_PORTABLE_ZERO_DEPENDENCIES.zip`: unzip anywhere and run
  `win-unpacked\deemix-gui.exe`.

## Windows x64 — installer
- Run `..._WINDOWS_SETUP_ZERO_DEPENDENCIES.exe`:
  - choose the installation folder, start-menu/desktop shortcuts optional;
  - per-user install (no admin) by default;
  - silent install: `deemix-gui_..._setup.exe /S`;
  - uninstall via Settings → Apps or the uninstaller; user data in the
    deemix config folder (`%APPDATA%\deemix`) is **not** deleted by the
    installer (upstream NSIS setting `deleteAppDataOnUninstall` applies to
    Electron app-data only — back up the deemix folder manually if needed).

SmartScreen may warn because the binaries are unsigned; only continue if the
SHA256 matches `checksums_sha256.txt`.

## Updating
Download the new version and install/run over the old one; settings and the
download queue are stored outside the app bundle and are preserved.
There is no auto-updater in this build (same as upstream).

## Uninstall
macOS: delete the `.app`. Windows portable: delete the folder/exe.
Windows setup: use the uninstaller. Optionally delete the deemix config folder.
