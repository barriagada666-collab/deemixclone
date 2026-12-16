#!/usr/bin/env bash
# Build the complete deemix-gui release set (GUI only, no standalone server):
#   macOS universal DMG + ZIP, Windows portable ZIP+EXE, Windows setup EXE,
#   source ZIP and SHA256 checksums, all under release/<tag>/.
# Every artifact is built from the same tree/version stamp in one run.
set -euo pipefail
cd "$(dirname "$0")/.."

TAG="${1:-v$(date +%Y.%m.%d)}"
OUT="release/$TAG"
mkdir -p "$OUT"

# Captura de errores de compilación/empaquetado (debug y release):
# toda la salida se guarda en release/<tag>/build.log y, si algo falla,
# se escribe BUILD_ERROR.log con el resumen y las últimas líneas.
LOG_FILE="$OUT/build.log"
: > "$LOG_FILE"
exec > >(tee -a "$LOG_FILE") 2>&1

cleanup() { yarn reset-version >/dev/null 2>&1 || true; }
on_error() {
	set +e
	local code=$?
	{
		echo "BUILD FAILED (exit $code) at $(date -u +%FT%TZ)"
		echo "--- last 100 log lines ---"
		tail -n 100 "$LOG_FILE" || true
	} >> "$OUT/BUILD_ERROR.log"
	echo "BUILD FAILED (exit $code) — see $OUT/BUILD_ERROR.log" >&2
	exit "$code"
}
trap cleanup EXIT
trap on_error ERR

echo "== Stamping version and building server+webui bundles =="
yarn set-version
# Este set incluye artefactos macOS y Windows: asegura ambas herramientas
# portables (predist ya no descarga la de otra plataforma por su cuenta).
node scripts/fetch-tools.js darwin win32
yarn predist

echo "== macOS universal DMG =="
./node_modules/.bin/electron-builder --mac dmg:universal

echo "== Windows portable + NSIS setup (x64) =="
./node_modules/.bin/electron-builder --win portable nsis --x64

echo "== Assembling release artifacts in $OUT =="
cp "dist/deemix-gui-mac-universal.dmg" "$OUT/deemix-gui_${TAG}_MACOS_UNIVERSAL.dmg"

# ditto preserves macOS bundle metadata/resource forks (unlike plain zip).
ditto -c -k --sequesterRsrc --keepParent --zlibCompressionLevel 9 "dist/mac-universal/deemix-gui.app" \
  "$OUT/deemix-gui_${TAG}_MACOS_UNIVERSAL.zip"

cp "dist/deemix-gui-portable.exe" "$OUT/deemix-gui_${TAG}_WINDOWS_PORTABLE.exe"

# Portable folder ZIP: the unpacked app runs from any folder, no install.
(cd dist && zip -r -9 -q "../$OUT/deemix-gui_${TAG}_WINDOWS_PORTABLE_ZERO_DEPENDENCIES.zip" "win-unpacked")

cp "dist/deemix-gui_setup.exe" "$OUT/deemix-gui_${TAG}_WINDOWS_SETUP_ZERO_DEPENDENCIES.exe"

echo "== Source ZIP (tracked files; webui vendored) =="
export RELEASE_TAG="$TAG"
python3 - <<'PY'
import subprocess, zipfile, pathlib, os
out = pathlib.Path("release") / os.environ.get("RELEASE_TAG", "")
name = f"deemix-gui_{out.name}_SOURCE.zip"
files = subprocess.check_output(["git", "ls-files"], text=True).splitlines()
# El webui está incluido en el repo (vendored): solo se añade aparte si
# fuese un submodule real (webui/.git presente).
sub = []
if (pathlib.Path("webui") / ".git").exists():
    sub = subprocess.check_output(["git", "-C", "webui", "ls-files"], text=True).splitlines()
with zipfile.ZipFile(out / name, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for f in files:
        p = pathlib.Path(f)
        if p.is_file():
            z.write(p)
    for f in sub:
        p = pathlib.Path("webui") / f
        if p.is_file():
            z.write(p, f"webui/{f}")
print("wrote", out / name)
PY

echo "== Checksums =="
(cd "$OUT" && shasum -a 256 deemix-gui_* > checksums_sha256.txt)
ls -lh "$OUT"
echo "Release set ready in $OUT"
