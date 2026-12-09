# DeemixClone v1.1.0 — Notas de lanzamiento

**Fecha:** 2026-12-09
**Target:** `net11.0` / `net11.0-windows` · **C# 15** · SDK 11.0.101
**Instalador:** Inno Setup 7.1.1 x64 (SHA256 verificado `8a5a6711c3766a6e5fb74f280ba0e3551e719ce94538d901fdbd1f8f9920b3f0`)

## Qué incluye

- Todo lo de v1.0.0 (Core .NET 11, UI WinForms para Windows, instalador Inno Setup 7.1.1).
- **Ecualizador peaking** de 3 bandas (biquad, ganancia en dB) en el Core.
- **Descargas multihilo**: `DownloadQueue.ProcessAsync` con paralelismo limitado y thread-safe; botón «Procesar todas (multihilo)» en la UI.
- **GUI para macOS (nueva)**: aplicación Avalonia con pestañas Catálogo, Descargas, Etiquetas ID3v1, Ecualizador y Acerca de.
- **Distribución macOS universal zero-dependencies**: binario Mach-O universal x86_64 + arm64, self-contained single-file (Apple Silicon M1 y Intel), sin .NET Runtime externo.
- Distribuciones Windows **ZERO DEPENDENCIES**: self-contained, single-file, sin descargas durante la instalación.
- `checksums_sha256.txt` con los hashes de los artefactos Windows y `checksums_macos_sha256.txt` para el paquete macOS.

## Artefactos

| Archivo | Descripción |
|---|---|
| `DeemixClone_v1.1.0_NET11_DEBUG.zip` | Build Debug con PDB portable |
| `DeemixClone_v1.1.0_NET11_PORTABLE_ZERO_DEPENDENCIES.zip` | Portable Windows x64 |
| `DeemixClone_v1.1.0_NET11_PORTABLE_ARM64_ZERO_DEPENDENCIES.zip` | Portable Windows ARM64 |
| `DeemixClone_v1.1.0_NET11_SETUP_ZERO_DEPENDENCIES.exe` | Instalador Inno Setup 7.1.1 x64 |
| `DeemixClone_v1.1.0_NET11_MACOS_UNIVERSAL_ZERO_DEPENDENCIES.zip` | macOS universal (x86_64 + arm64), single-file |
| `checksums_sha256.txt` | SHA256 de los artefactos Windows |
| `checksums_macos_sha256.txt` | SHA256 del artefacto macOS |

## Validaciones

- Restauración limpia, compilación Debug y Release con **0 errores y 0 advertencias** (`-warnaserror`).
- Análisis estático `dotnet format --verify-no-changes`.
- **49/49 pruebas** superadas (34 originales + ecualizador + descargas en paralelo).
- Publicación self-contained verificada para `win-x64`, `win-arm64`, `osx-arm64` y `osx-x64`; binario macOS universal creado con `lipo` y arranque verificado en Apple Silicon (M1).
- Validación de artefactos y firma PE en CI; verificación de checksums antes de publicar el Release.

## Limitaciones conocidas

Siguen siendo brechas: descarga remota desde servicios de música, conversión FLAC/320 kbps, etiquetas Vorbis, reproducción MP3/FLAC, letras sincronizadas, gestión de cuentas, integración Gemini y vistas de álbumes/artistas/playlists. Ver sección «Brechas funcionales» del README.

## Instalación rápida

Windows portable: extraer el ZIP y ejecutar `DeemixClone.exe`. Instalador: ejecutar el `.exe` (instalación silenciosa con `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`).

macOS: extraer el ZIP, dar permiso de ejecución (`chmod +x DeemixClone`) y abrir el binario; no requiere instalar .NET.

Los datos se guardan en la carpeta de datos de usuario de la aplicación y se conservan al actualizar o desinstalar.
