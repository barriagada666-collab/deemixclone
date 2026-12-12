# Notas de release — deemix-gui v2026.12.17

[![Release v2026.12.17](https://img.shields.io/badge/Release-v2026.12.17-d63384?style=for-the-badge&logo=github&logoColor=white&labelColor=831843)](CHANGELOG.md)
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
| `deemix-gui_v2026.12.17_MACOS_UNIVERSAL.dmg` / `.zip` | Apple Silicon + Intel. Sin firmar: clic derecho → Abrir. |
| `deemix-gui_v2026.12.17_WINDOWS_PORTABLE.exe` + `.zip` | Portátil, sin instalar ni administrador. |
| `deemix-gui_v2026.12.17_WINDOWS_SETUP_ZERO_DEPENDENCIES.exe` | Instalador NSIS por usuario, silencioso con `/S`. |
| `deemix-gui_v2026.12.17_SOURCE.zip` | Código fuente (GUI + webui). |
| `checksums_sha256.txt` | SHA256 de todos los archivos. |

Verificación: `shasum -a 256 -c checksums_sha256.txt` (macOS/Linux) o
`certutil -hashfile <archivo> SHA256` (Windows).

## Novedades principales

- Electron 45.7, Node 22, TypeScript 5.9, Express 4.22.3, Vue 2.7.16,
  Jest 30 y ESLint 8.
- Seguridad: secreto de sesión eliminado, TLS restaurado, path traversal
  corregido y renderer de Electron aislado.
- Fiabilidad: captura de errores, cola resistente a fallos y escritura atómica.
- Descargas: URLs canónicas de respaldo y corrección del crash `HREF`/`map_track`.
- Pruebas: 7/7 suites del servidor (27 pruebas) y 4/4 del webui (13).

## Historial reciente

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
- Los artefactos de `release/` se compilaron en macOS; no se probaron en un
  Windows limpio. Ver [QA_REPORT.md](QA_REPORT.md).
- Se necesita internet para Deezer. "Sin dependencias" se refiere solo a
  runtimes locales.
- Los flujos reales de login/descarga requieren `DEEMIX_LIVE_TESTS=1` y un
  `DEEZER_ARL` real.
