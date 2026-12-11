#!/usr/bin/env bash
# Publica los artefactos autocontenidos de DeemixClone para macOS (universal
# x86_64+arm64) y Windows (x64 y ARM64), en Debug o Release.
#
# Uso: ./scripts/publish-artifacts.sh [Debug|Release]
#
# Captura de errores: cada paso escribe su log en artifacts/logs/<paso>.log;
# si algo falla se anade el resumen a artifacts/logs/BUILD_ERROR.log y el
# script termina con codigo distinto de cero.
set -euo pipefail
cd "$(dirname "$0")/.."

CONFIG="${1:-Release}"
case "$CONFIG" in
	Debug | Release) ;;
	*)
		echo "Configuracion no valida: $CONFIG (usa Debug o Release)" >&2
		exit 2
		;;
esac

PROJECT="src/DeemixClone.UI/DeemixClone.UI.csproj"
OUT="artifacts/$CONFIG"
LOG_DIR="artifacts/logs"
ERROR_LOG="$LOG_DIR/BUILD_ERROR.log"
mkdir -p "$OUT" "$LOG_DIR"
: > "$ERROR_LOG"

run_step() {
	local name="$1"
	shift
	local log="$LOG_DIR/${CONFIG}-${name}.log"
	printf '==> %s (%s)\n' "$name" "$CONFIG"
	if ! "$@" >"$log" 2>&1; then
		{
			echo "BUILD FAILED: $name ($CONFIG) at $(date -u +%FT%TZ)"
			echo "--- last 80 log lines ($log) ---"
			tail -n 80 "$log" || true
		} | tee -a "$ERROR_LOG" >&2
		exit 1
	fi
}

# Windows x64 y ARM64 (single-file, self-contained).
run_step win-x64 dotnet publish "$PROJECT" -c "$CONFIG" -r win-x64 --self-contained true \
	-p:PublishSingleFile=true -o "$OUT/win-x64"
run_step win-arm64 dotnet publish "$PROJECT" -c "$CONFIG" -r win-arm64 --self-contained true \
	-p:PublishSingleFile=true -o "$OUT/win-arm64"

# macOS: publicaciones separadas + binario universal con lipo.
run_step macos-arm64 dotnet publish "$PROJECT" -c "$CONFIG" -r osx-arm64 --self-contained true \
	-p:PublishSingleFile=true -o "$OUT/macos/arm64"
run_step macos-x64 dotnet publish "$PROJECT" -c "$CONFIG" -r osx-x64 --self-contained true \
	-p:PublishSingleFile=true -o "$OUT/macos/x64"
mkdir -p "$OUT/macos/universal"
run_step macos-universal lipo -create \
	-output "$OUT/macos/universal/DeemixClone" \
	"$OUT/macos/arm64/DeemixClone" "$OUT/macos/x64/DeemixClone"

echo
echo "Artefactos $CONFIG listos en $OUT:"
echo "  Windows x64:  $OUT/win-x64/DeemixClone.exe"
echo "  Windows ARM64: $OUT/win-arm64/DeemixClone.exe"
echo "  macOS universal: $(lipo -info "$OUT/macos/universal/DeemixClone" 2>/dev/null || true)"
# Sin errores: no dejar un BUILD_ERROR.log vacio que confunda.
rm -f "$ERROR_LOG"
