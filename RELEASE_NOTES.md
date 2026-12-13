# Notas de release — deemix-gui v2026.12.19

[![Release v2026.12.19](https://img.shields.io/badge/Release-v2026.12.19-d63384?style=for-the-badge&logo=github&logoColor=white&labelColor=831843)](https://github.com/barriagada666-collab/deemixclone/releases/tag/v2026.12.19)
[![Sin dependencias](https://img.shields.io/badge/Sin%20dependencias-0d9488?style=for-the-badge&labelColor=115e59)](INSTALLATION.md)
[![SHA256](https://img.shields.io/badge/SHA256-d97706?style=for-the-badge&labelColor=78350f)](#descargas)

Release actual de la GUI completa (Electron + servidor + webui incluidos).
La réplica .NET 11 / Avalonia se documenta aparte en
[dotnet/README.md](dotnet/README.md) (v1.3.1).

## Descargas

Todos los archivos llevan el mismo tag y `checksums_sha256.txt`.
**Verifica el SHA256 antes de ejecutarlos.**

| Archivo | Uso |
| --- | --- |
| `deemix-gui_v2026.12.19_MACOS_UNIVERSAL.dmg` / `.zip` | Apple Silicon + Intel (`x86_64 arm64`). Sin firmar: clic derecho → Abrir. |
| `deemix-gui_v2026.12.19_WINDOWS_PORTABLE.exe` + `..._ZERO_DEPENDENCIES.zip` | Portátil, sin instalar ni administrador. |
| `deemix-gui_v2026.12.19_WINDOWS_SETUP_ZERO_DEPENDENCIES.exe` | Instalador NSIS x64 por usuario, silencioso con `/S`. |
| `deemix-gui_v2026.12.19_SOURCE.zip` | Código fuente (GUI + webui). |
| `checksums_sha256.txt` | SHA256 de todos los archivos. |

Verificación: `shasum -a 256 -c checksums_sha256.txt` (macOS/Linux) o
`certutil -hashfile <archivo> SHA256` (Windows).

## Novedades principales

- **Webui 2.0.0: migración completa a Vue 3.5** (vue-router 4, vuex 4,
  vue-i18n 11) y **Tailwind 3**.
- Electron 45.7, Node 22, TypeScript 5.9, Express 4.22.3, Jest 30, ESLint 8.
- **Seguridad**: secreto de sesión eliminado, TLS restaurado, path traversal
  corregido, renderer aislado y comparación de origen exacta en la navegación.
- **Fiabilidad**: captura de errores, cola resistente a fallos, escritura
  atómica y corrección del crash `HREF`/`map_track`.
- **Pruebas**: 7/7 suites del servidor (27 pruebas) y 4/4 del webui (20).

## Historial reciente

- **v2026.12.19** — re-empaquetado desde `main`: mismos binarios reparados que
  v2026.12.18, con sello de versión y documentación al día.
- **v2026.12.18** — Vue 3.5 + Tailwind 3, reparación de i18n/tabs detectada al
  probar la app real, insignias y documentación modernizadas.
- **v2026.12.17** — corrección del crash `HREF`, enlaces del About actualizados.
- **v2026.12.16** — reparación de enlaces de descarga y captura de errores.
- **v2026.12.15** — actualización de dependencias (Electron 39 → 45, Jest 30).
- **v2026.12.14 → v2026.12.9** — limpieza, interfaz adaptable y reparación
  de la navegación.
- **v2026.12.8** — base de la modernización de 2026.

Detalle completo en [CHANGELOG.md](CHANGELOG.md).

## Limitaciones

- Los binarios no están firmados (sin certificados): avisos de Gatekeeper y
  SmartScreen esperados.
- Los artefactos de Windows se compilaron en macOS; no se probaron en un
  Windows limpio. Ver [QA_REPORT.md](QA_REPORT.md).
- Se necesita internet para Deezer. "Sin dependencias" se refiere solo a
  runtimes locales.
- Los flujos reales de login/descarga requieren `DEEMIX_LIVE_TESTS=1` y un
  `DEEZER_ARL` real.
