# DeemixClone v1.0.0 — Notas de lanzamiento

**Fecha:** 2026-12-08
**Target:** `net11.0` / `net11.0-windows` · **C# 15** · SDK 11.0.101
**Instalador:** Inno Setup 7.1.1 x64 (SHA256 verificado `8a5a6711c3766a6e5fb74f280ba0e3551e719ce94538d901fdbd1f8f9920b3f0`)

## Qué incluye

- Código fuente .NET 11: biblioteca Core multiplataforma y aplicación WinForms.
- Catálogo local, parser de enlaces e ISRC, cola de descargas, etiquetado ID3v1 y reproductor WAV.
- Distribuciones **ZERO DEPENDENCIES**: self-contained, single-file, sin descargas durante la instalación.
- Paquete portable x64 y ARM64, instalador x64, build DEBUG con símbolos.
- `checksums_sha256.txt` con los hashes de los artefactos. El repositorio incluye README, CHANGELOG y RELEASE_NOTES.

## Artefactos

| Archivo | Descripción |
|---|---|
| `DeemixClone_v1.0.0_NET11_DEBUG.zip` | Build Debug con PDB portable |
| `DeemixClone_v1.0.0_NET11_PORTABLE_ZERO_DEPENDENCIES.zip` | Portable Windows x64 |
| `DeemixClone_v1.0.0_NET11_PORTABLE_ARM64_ZERO_DEPENDENCIES.zip` | Portable Windows ARM64 |
| `DeemixClone_v1.0.0_NET11_SETUP_ZERO_DEPENDENCIES.exe` | Instalador Inno Setup 7.1.1 x64 |
| `checksums_sha256.txt` | SHA256 de todos los artefactos |

## Validaciones

- Restauración limpia, compilación Debug y Release con **0 errores y 0 advertencias** (`-warnaserror`).
- Análisis estático `dotnet format --verify-no-changes`.
- **34/34 pruebas** superadas (parser y casos límite, cola, catálogo, etiquetado, rutas de datos y descarga local).
- Publicación self-contained verificada para `win-x64` y `win-arm64` (un único ejecutable por arquitectura).
- Validación de artefactos y firma PE en CI; verificación de checksums antes de publicar el Release.

## Limitaciones conocidas

No se replicaron en v1.0.0: descarga remota desde servicios de música, conversión FLAC/320 kbps, etiquetas Vorbis, reproducción MP3/FLAC, ecualizador, letras sincronizadas, gestión de cuentas, integración Gemini y vistas de álbumes/artistas/playlists. Ver sección «Brechas funcionales» del README.

## Instalación rápida

Portable: extraer el ZIP y ejecutar `DeemixClone.exe`.
Instalador: ejecutar el `.exe` (instalación silenciosa con `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`).

Los datos se guardan en `%APPDATA%\DeemixClone` y se conservan al actualizar o desinstalar.
