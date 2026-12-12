# deemix-gui (`deemixclone`)

[![CI GUI](https://github.com/barriagada666-collab/deemixclone/actions/workflows/gui.yml/badge.svg?branch=main)](https://github.com/barriagada666-collab/deemixclone/actions/workflows/gui.yml)
[![CI .NET](https://github.com/barriagada666-collab/deemixclone/actions/workflows/net11.yml/badge.svg?branch=main)](https://github.com/barriagada666-collab/deemixclone/actions/workflows/net11.yml)
[![Licencia: GPL-3.0](https://img.shields.io/badge/Licencia-GPL--3.0-007ec6?style=for-the-badge&logo=gnu&logoColor=white)](LICENSE.txt)
[![GUI v2026.12.17](https://img.shields.io/badge/GUI-v2026.12.17-2ea44f?style=for-the-badge&logo=electron&logoColor=white)](CHANGELOG.md)
[![.NET v1.3.1](https://img.shields.io/badge/.NET-v1.3.1-512bd4?style=for-the-badge&logo=dotnet&logoColor=white)](dotnet/README.md)
[![Node >= 20](https://img.shields.io/badge/Node-%3E%3D20-339933?style=for-the-badge&logo=node.js&logoColor=white)](package.json)

Aplicación de escritorio Electron que integra `deemix-webui` y la librería
`deemix-js` en una única interfaz **sin dependencias locales** para descargar
música de Deezer.

Este repositorio — [`barriagada666-collab/deemixclone`](https://github.com/barriagada666-collab/deemixclone) — es la sede canónica de la GUI completa.
El desarrollo original está replicado en [GitLab](https://gitlab.com/barriagada666/deemix-gui),
y bajo [`dotnet/`](dotnet/README.md) vive una réplica en .NET 11 / Avalonia con
sus propias versiones `v1.*` e integración continua. El webui está **incluido**
en `webui/`, así que no hace falta inicializar submodules.

> **Versión actual:** GUI **v2026.12.17** · réplica .NET **v1.3.1**.
> Historial: [CHANGELOG.md](CHANGELOG.md) · [RELEASE_NOTES.md](RELEASE_NOTES.md).

---

## Novedades

- **Stack moderno y soportado:** Electron 45.7, Node 22 (incrustado en los
  binarios del servidor), TypeScript 5.9, Express 4.22.3, Vue 2.7.16 (última
  Vue 2, con Composition API nativa), Rollup 2.79 + esbuild 0.28, Jest 30 y
  ESLint 8.
- **Seguridad reforzada:** sin secreto de sesión hardcoded, verificación TLS
  restaurada, path traversal corregido y renderer de Electron aislado con
  listas de permisos para navegación e IPC. Ver [AUDIT.md](AUDIT.md) y
  [SECURITY.md](SECURITY.md).
- **Fiabilidad:** captura de errores en el proceso principal de Electron y en
  el servidor embebido, cola resistente a fallos por ficha, escritura atómica
  de la cola y fallback a URLs canónicas de Deezer para álbumes y playlists.
- **Interfaz adaptable:** la barra lateral se reduce automáticamente, la barra
  de descargas se convierte en panel en ventanas estrechas y los cambios de
  tema son accesibles con teclado.
- **CI en dos plataformas:** GitHub Actions (`.github/workflows/gui.yml` y
  `net11.yml`) además de GitLab CI (`.gitlab-ci.yml`).

## Descargas (artefactos sin dependencias)

Los usuarios finales **no necesitan instalar Node, .NET ni Python**. Verifica
siempre cada descarga con `checksums_sha256.txt` antes de ejecutarla.

| Artefacto | Comando | Notas |
| --- | --- | --- |
| Servidor independiente (Linux/Windows/macOS x64+arm64) | `yarn dist-server` | Un binario por plataforma con Node 22 incrustado (`@yao-pkg/pkg`) y copias comprimidas con xz-ultra. |
| App macOS universal | `yarn dist-mac-universal` | Una `.app` **x64+arm64** en un DMG LZMA (ULFO), `compression: maximum`. Sin firmar: clic derecho → Abrir en el primer inicio. |
| Portable de Windows | `yarn dist-win-portable` | `.exe` portable único (NSIS LZMA, compresión máxima), sin instalación. En macOS/Linux hace falta Wine para el stub de NSIS; el job de Windows de CI lo genera nativamente. |
| Instalador de Windows / AppImage+deb de Linux | `yarn dist` | Objetos estándar de electron-builder. |

El conjunto completo de release se genera con:

```sh
./scripts/package-release.sh v2026.12.17
```

Escribe `release/v2026.12.17/` (DMG + ZIP universal, EXE portable + ZIP,
EXE de instalación, ZIP de fuentes, `checksums_sha256.txt` y logs de build).

## Inicio rápido

```sh
# Producción
git clone https://github.com/barriagada666-collab/deemixclone.git . && yarn install-all

# Desarrollo
git clone https://github.com/barriagada666-collab/deemixclone.git . && yarn install-all-dev
```

## Ejecutar desde el código fuente

Requisitos: **Node >= 20** e **yarn 1.x** (classic: es el que usan los
lockfiles). El webui está incluido en `webui/` (incorporado desde
deemix-webui, sin paso de submodule).

```sh
yarn install-all        # o yarn install-all-dev para desarrollo
yarn start              # app Electron en modo desarrollo
yarn dev                # observa servidor + webui mientras desarrollas
```

Puedes cambiar el puerto por defecto definiendo la variable de entorno
`PORT` antes de iniciar la app.

### Variables de entorno

| Variable | Uso |
| --- | --- |
| `PORT` / `DEEMIX_SERVER_PORT` | Puerto del servidor (por defecto 6595). |
| `DEEMIX_SESSION_SECRET` | Secreto de la cookie de sesión. Si no se define, se genera uno aleatorio por proceso (los logins no sobreviven un reinicio). |
| `DEEMIX_SINGLE_USER` | `1`/`true` para activar el modo usuario único (equivalente a `--singleuser`). |
| `DEEMIX_DATA_DIR` | Ruta de datos/config de deemix (la usa la suite de pruebas para aislarse). |
| `DEEMIX_LIVE_TESTS=1` | Ejecuta también los tests que hablan con la API real de Deezer (requiere red; los tests de login necesitan un `DEEZER_ARL` real). |

## Estructura del proyecto

| Ruta | Contenido |
| --- | --- |
| `index.js`, `preload.js` | Proceso principal de Electron y el puente preload reforzado. |
| `server/` | Servidor deemix embebido en TypeScript/Express. |
| `webui/` | Webui de Vue 2.7 incorporado (Rollup + esbuild). |
| `dotnet/` | Réplica en .NET 11 / Avalonia (versiones `v1.*`). |
| `scripts/` | Sellado de versión y empaquetado de releases. |
| `build/` | Iconos de la aplicación. |

## Compilación

Para compilar necesitas git y el repositorio clonado con `git`. Instala las
dependencias de los tres paquetes (raíz, `server` y `webui`) con
`yarn install-all-dev` y, desde la raíz:

```sh
yarn dist              # paquete distribuible para el SO actual
yarn dist-server       # binario independiente del servidor, sin dependencias
yarn dist-mac-universal
yarn dist-win-portable
```

El procedimiento completo está en [BUILD.md](BUILD.md).

## Pruebas

```sh
yarn --cwd server test   # 7 suites · 27 pruebas, 7 en vivo omitidas
yarn --cwd webui test    # 4 suites · 13 pruebas
yarn --cwd server tsc-check
yarn --cwd server lint
yarn --cwd webui lint
node --check index.js && node --check preload.js
```

Los tests en vivo de Deezer son opcionales:
`DEEMIX_LIVE_TESTS=1 DEEZER_ARL=<tu-arl> yarn --cwd server test`.
Ver [TESTING.md](TESTING.md) y [QA_REPORT.md](QA_REPORT.md).

## Documentación

| Documento | Uso |
| --- | --- |
| [CHANGELOG.md](CHANGELOG.md) | Historial de cambios por versión. |
| [RELEASE_NOTES.md](RELEASE_NOTES.md) | Artefactos y novedades del release actual. |
| [INSTALLATION.md](INSTALLATION.md) | Guía de instalación, actualización y desinstalación. |
| [BUILD.md](BUILD.md) | Compilación y empaquetado desde el código. |
| [TESTING.md](TESTING.md) | Suites automáticas y checklist manual. |
| [AUDIT.md](AUDIT.md) | Auditoría de la base de reparación de 2026. |
| [SECURITY.md](SECURITY.md) | Refuerzos y reporte de vulnerabilidades. |
| [QA_REPORT.md](QA_REPORT.md) | Evidencia de verificación y limitaciones declaradas. |
| [dotnet/README.md](dotnet/README.md) | Guía de la réplica .NET 11 / Avalonia. |

## Contribuir

Antes de pedir una función nueva, revisa si ya hay un issue abierto. Para
enviar un PR, haz un fork, trabaja en una rama y ejecuta las suites anteriores
antes de proponerlo. Mantén la documentación sincronizada con los cambios.

## Licencia

Este programa es software libre: puedes redistribuirlo o modificarlo bajo los
términos de la GNU General Public License publicada por la Free Software
Foundation, versión 3 o (a tu elección) cualquier versión posterior.

Se distribuye con la esperanza de que sea útil, pero **SIN NINGUNA GARANTÍA**;
ni siquiera la garantía implícita de COMERCIABILIDAD o IDONEIDAD PARA UN
PROPÓSITO PARTICULAR. Consulta la GNU General Public License para más detalles.

Deberías haber recibido una copia de la GNU General Public License junto con
este programa. Si no, consulta <https://www.gnu.org/licenses/>.
