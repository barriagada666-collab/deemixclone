# Build guide — deemix-gui

Requirements (development only; end users need none of this):
- Node.js >= 20, yarn classic 1.x, git (submodules), zip/unzip, ditto (macOS release script).

```sh
git clone https://gitlab.com/barriagada666/deemix-gui.git
cd deemix-gui && git submodule update --init --recursive
yarn install-all-dev
```

## Individual builds
```sh
yarn --cwd server build     # embedded server bundle -> server/dist/app.js
yarn --cwd webui build      # webui bundle          -> webui/public/js/bundle.js
yarn start                  # Electron app (dev)
yarn start-server           # embedded server only, node server/dist/app.js
yarn dist                   # electron-builder for the current OS
```

## Full GUI release set (macOS Universal + Windows portable + setup)
Run on Apple Silicon/Intel macOS:
```sh
./scripts/package-release.sh v2026.12.8
```
This stamps one version into every artifact, builds server+webui, then:
- macOS universal DMG (`dmg:universal`, ULFO) + ZIP of the `.app` (ditto);
- Windows **portable** and **NSIS setup** EXE (x64 — `--x64` is explicit;
  without it electron-builder would target the host arm64);
- source ZIP from tracked files (gui + webui submodule);
- `release/<tag>/checksums_sha256.txt`.

Outputs land in `release/<tag>/` with names
`deemix-gui_<tag>_MACOS_UNIVERSAL.{dmg,zip}`,
`deemix-gui_<tag>_WINDOWS_PORTABLE{,_ZERO_DEPENDENCIES.zip}`,
`deemix-gui_<tag>_WINDOWS_SETUP_ZERO_DEPENDENCIES.exe`,
`deemix-gui_<tag>_SOURCE.zip`.

Notes:
- Building Windows artifacts on macOS works with electron-builder's bundled
  NSIS/7-Zip (no Wine needed for portable/NSIS in builder 26); code signing
  is skipped without certificates and is reported as such in build logs.
- `compression: maximum` + ULFO (builder 26 dropped the old ULMO format).
- The version stamp is reset to `0.0.0` after packaging (trap in the script).

## CI
`.gitlab-ci.yml`: `test:linux` (build+typecheck+tests of server and webui),
cross-built artifacts on Linux, Windows portable on a SaaS Windows runner and
macOS universal on a self-hosted `macos` runner (tag-triggered).
