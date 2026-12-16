# Build guide — deemix-gui

Requirements (development only; end users need none of this):
- Node.js >= 20, yarn classic 1.x, git, zip/unzip, ditto (macOS release script).
- The webui is vendored under `webui/`, so no submodule step is needed.

```sh
git clone https://github.com/barriagada666-collab/deemixclone.git
cd deemixclone && yarn install-all-dev
```

## Individual builds
```sh
yarn fetch-tools            # yt-dlp + ffmpeg portables -> build/bin/<plataforma>/
yarn --cwd server build     # embedded server bundle -> server/dist/app.js
yarn --cwd webui build      # webui bundle          -> webui/public/js/bundle.js
yarn start                  # Electron app (dev)
yarn start-server           # embedded server only, node server/dist/app.js
yarn dist                   # electron-builder for the current OS
```

`yarn fetch-tools` (lo ejecuta `predist`) descarga versiones fijadas de
`yt-dlp` y `ffmpeg` con verificación SHA-256 en `build/bin/` (ignorado por git).
En macOS une el `ffmpeg` de arm64 y x64 con `lipo` en un binario universal.
Los instaladores los copian a `Resources/bin` y el servidor los prefiere sobre
el `PATH`, así que la descarga de Spotify funciona sin Homebrew ni pip. En
Windows x64 se usan los binarios de `build/bin/win32`; Linux sigue usando las
herramientas del sistema. spotDL es opcional (si está en el `PATH` se usa).

## Full GUI release set (macOS Universal + Windows portable + setup)
Run on Apple Silicon/Intel macOS:
```sh
./scripts/package-release.sh v2026.12.17
```
This stamps one version into every artifact, builds server+webui, then:
- macOS universal DMG (`dmg:universal`, ULFO) + ZIP of the `.app` (ditto);
- Windows **portable** and **NSIS setup** EXE (x64 — `--x64` is explicit;
  without it electron-builder would target the host arm64);
- source ZIP from tracked files (gui + vendored webui);
- `release/<tag>/checksums_sha256.txt`.

Outputs land in `release/<tag>/` with names
`deemix-gui_<tag>_MACOS_UNIVERSAL.{dmg,zip}`,
`deemix-gui_<tag>_WINDOWS_PORTABLE{,_ZERO_DEPENDENCIES.zip}`,
`deemix-gui_<tag>_WINDOWS_SETUP_ZERO_DEPENDENCIES.exe`,
`deemix-gui_<tag>_SOURCE.zip`.

Notes:
- Building Windows artifacts on macOS needs Wine for the NSIS stub; the
  GitHub Actions and GitLab Windows jobs build them natively without Wine.
  Code signing is skipped without certificates and is reported in build logs.
- `compression: maximum` + ULFO (builder 26 dropped the old ULMO format).
- The version stamp is reset to `0.0.0` after packaging (trap in the script).

## CI
`.gitlab-ci.yml`: `test:linux` (build+typecheck+tests of server and webui),
cross-built artifacts on Linux, Windows portable on a SaaS Windows runner and
macOS universal on a self-hosted `macos` runner (tag-triggered).
