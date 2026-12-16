# deemix-gui (`deemixclone`)

<p align="center">
  <img src="build/icon.svg" alt="Logo de la aplicación" width="110" />
</p>

[![CI GUI](https://img.shields.io/github/actions/workflow/status/barriagada666-collab/deemixclone/gui.yml?branch=main&label=CI%20GUI&logo=github&style=for-the-badge&labelColor=24292f)](https://github.com/barriagada666-collab/deemixclone/actions/workflows/gui.yml)
[![GUI v2026.12.19](https://img.shields.io/badge/GUI-v2026.12.19-8b5cf6?style=for-the-badge&logo=electron&logoColor=white&labelColor=4c1d95)](CHANGELOG.md)
[![Electron 45.7](https://img.shields.io/badge/Electron-45.7-fe7d37?style=for-the-badge&logo=electron&logoColor=white&labelColor=7a3e00)](package.json)
[![TypeScript 5.9](https://img.shields.io/badge/TypeScript-5.9-3178c6?style=for-the-badge&logo=typescript&logoColor=white&labelColor=1e3a8a)](server/package.json)
[![Node >= 20](https://img.shields.io/badge/Node-%3E%3D20-339933?style=for-the-badge&logo=node.js&logoColor=white&labelColor=14532d)](package.json)
[![Plataformas](https://img.shields.io/badge/Plataformas-macOS%20%7C%20Windows%20%7C%20Linux-f97316?style=for-the-badge&labelColor=9a3412)](#descargas)
[![Licencia: GPL-3.0](https://img.shields.io/badge/Licencia-GPL--3.0-0891b2?style=for-the-badge&logo=gnu&logoColor=white&labelColor=0e4f63)](LICENSE.txt)

Descarga música de Deezer desde una aplicación de escritorio. Incluye el
servidor y la interfaz web en un solo paquete: **no hay que instalar Node ni
dependencias adicionales**.

## Qué hace

- Busca música en Deezer: pistas, álbumes, artistas, listas y charts.
- Descarga canciones en la calidad elegida y organiza la cola de descargas.
- Guarda preferencias y sesión en la carpeta de configuración del usuario.

El servidor y el webui viven dentro de la app. El webui está incluido en
`webui/` (sin submodules) y la réplica en .NET 11 / Avalonia está en
[`dotnet/`](dotnet/README.md).

> Versión actual: GUI **v2026.12.19** · réplica .NET **v1.3.1**.
> Historial: [CHANGELOG.md](CHANGELOG.md) · [RELEASE_NOTES.md](RELEASE_NOTES.md).

## Descarga de Spotify (opcional)

Además de convertir enlaces de Spotify a Deezer, la app puede descargar
pistas, álbumes y listas de Spotify directamente con un motor híbrido:

- Si `spotdl` está instalado se usa spotDL (mejor emparejamiento y metadatos).
- Si no, se descarga desde YouTube con `yt-dlp` y se convierte/etiqueta con
  `ffmpeg`.

`yt-dlp` y `ffmpeg` vienen **incluidos en el instalador** (macOS universal y
Windows x64): no hay que instalar nada. spotDL es opcional y, si está en el
`PATH`, se prefiere automáticamente. Las rutas se pueden forzar con
`SPOTDL_PATH`, `YTDLP_PATH` y `FFMPEG_PATH`. El motor se elige en
**Ajustes → Spotify** y las descargas se lanzan desde la página de la lista de
Spotify con **Descargar desde YouTube**.

## Descargas

Verifica siempre el archivo con `checksums_sha256.txt` antes de ejecutarlo.

| Artefacto | Uso |
| --- | --- |
| macOS universal (`.dmg` / `.zip`) | Apple Silicon + Intel. Sin firmar: clic derecho → Abrir. |
| Windows portable (`.exe` / `.zip`) | Se ejecuta desde cualquier carpeta, sin instalar ni permisos de administrador. |
| Windows setup (`.exe`) | Instalador NSIS por usuario, con modo silencioso `/S`. |
| Servidor independiente | Un binario por plataforma con Node 22 incrustado. |
| Código fuente (`.zip`) | GUI + webui del release. |

Para generar el conjunto completo:

```sh
./scripts/package-release.sh v2026.12.19
```

## Inicio rápido

```sh
git clone https://github.com/barriagada666-collab/deemixclone.git .
yarn install-all          # o yarn install-all-dev para desarrollo
yarn start
```

Requisitos para desarrollo: Node >= 20 y yarn 1.x. El puerto se cambia con la
variable `PORT` (por defecto, 6595).

### Variables de entorno

| Variable | Uso |
| --- | --- |
| `PORT` / `DEEMIX_SERVER_PORT` | Puerto del servidor (6595 por defecto). |
| `DEEMIX_SESSION_SECRET` | Secreto de la cookie. Si falta, se genera uno temporal. |
| `DEEMIX_SINGLE_USER` | `1`/`true` activa el modo usuario único. |
| `DEEMIX_DATA_DIR` | Ruta de datos/config de deemix. |
| `DEEMIX_LIVE_TESTS=1` | Incluye los tests que consultan Deezer en vivo. |

## Estructura

| Ruta | Contenido |
| --- | --- |
| `index.js`, `preload.js` | Proceso principal de Electron y puente preload. |
| `server/` | Servidor deemix embebido (TypeScript/Express). |
| `webui/` | Interfaz web de Vue 3.5 incluida. |
| `dotnet/` | Réplica en .NET 11 / Avalonia. |
| `scripts/` | Versionado y empaquetado. |

## Desarrollo

```sh
yarn dev                 # observa servidor + webui
yarn dist                # paquete para el sistema actual
yarn dist-server         # servidor independiente
yarn dist-mac-universal  # DMG universal
yarn dist-win-portable   # EXE portable
```

Pruebas: `yarn --cwd server test` (7 suites) y `yarn --cwd webui test` (4 suites).
Detalles en [TESTING.md](TESTING.md) y [BUILD.md](BUILD.md).

## Documentación

[CHANGELOG.md](CHANGELOG.md) · [RELEASE_NOTES.md](RELEASE_NOTES.md) ·
[INSTALLATION.md](INSTALLATION.md) · [BUILD.md](BUILD.md) ·
[TESTING.md](TESTING.md) · [AUDIT.md](AUDIT.md) · [SECURITY.md](SECURITY.md) ·
[QA_REPORT.md](QA_REPORT.md) · [dotnet/README.md](dotnet/README.md)

## Licencia

GPL-3.0 o posterior. Sin garantía de ningún tipo. Ver [LICENSE.txt](LICENSE.txt).
