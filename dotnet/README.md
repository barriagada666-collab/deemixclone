# DeemixClone

[![.NET 11](https://img.shields.io/badge/.NET-11.0-512bd4?style=for-the-badge&logo=dotnet&logoColor=white)](global.json)
[![Versión v1.3.1](https://img.shields.io/badge/Versi%C3%B3n-v1.3.1-2ea44f?style=for-the-badge&logo=github&logoColor=white)](../CHANGELOG.md)
[![Avalonia 12.2.1](https://img.shields.io/badge/Avalonia-12.2.1-8173e5?style=for-the-badge&logo=dotnet&logoColor=white)](src/DeemixClone.UI/DeemixClone.UI.csproj)
[![Pruebas: xUnit](https://img.shields.io/badge/Pruebas-xUnit%202.9.3-4c8da2?style=for-the-badge&logo=dotnet&logoColor=white)](tests/DeemixClone.Core.Tests/DeemixClone.Core.Tests.csproj)
[![CI .NET](https://github.com/barriagada666-collab/deemixclone/actions/workflows/net11.yml/badge.svg?branch=main)](https://github.com/barriagada666-collab/deemixclone/actions/workflows/net11.yml)
[![Licencia: GPL-3.0](https://img.shields.io/badge/Licencia-GPL--3.0-007ec6?style=for-the-badge&logo=gnu&logoColor=white)](../LICENSE.txt)

Aplicación de escritorio para descarga y gestión de música, reescrita en **.NET 11** a partir del proyecto original `deemixclone` (React 19 + TypeScript + Vite 8). Esta rama (`migration/net11`) constituye la versión **v1.3.1** y conserva la versión React estable en la rama `backup/react-stable`.

## Descripción

DeemixClone ofrece un catálogo local, cola de descargas multihilo y etiquetado ID3v1 de MP3. (No hay reproductor de audio en esta versión: el ecualizador del Core existe como control, pero sin reproducción que lo aplique.) Las distribuciones **Release** son **self-contained** y **single-file**: no requieren instalar .NET Runtime ni Desktop Runtime. El ZIP DEBUG incluye símbolos y no es single-file.

> **Alcance de v1.0.0:** es un rewrite del núcleo funcional, no una migración de un proyecto .NET previo (el repositorio original no contenía código .NET). Las funciones no replicadas se listan en [Brechas funcionales](#brechas-funcionales).

## Arquitectura

```
DeemixClone.slnx
├─ src/DeemixClone.Core        Biblioteca net11.0 (sin dependencias externas)
│   ├─ LinkParser              Enlaces Deezer/Spotify/Apple/YouTube/ISRC/archivos
│   ├─ LocalCatalog            Catálogo local de ejemplo
│   ├─ DownloadQueue           Cola con estados y delegado de descarga inyectable
│   ├─ LocalFileDownloader     Copia de archivos locales (descarga remota no implementada)
│   ├─ MetadataTagger          Etiquetas ID3v1 (MP3)
│   └─ DataPaths               Rutas persistentes y logging
├─ src/DeemixClone.UI          Avalonia UI net11.0 (single-file, Windows/macOS)
│   ├─ MainWindow.axaml.cs     Shell: sidebar de 7 secciones, buscador, barra de descargas
│   ├─ MainWindow.Pages.cs     Páginas Home/Search/Charts/Favorites/Analyzer/Settings/About
│   └─ Icons.g.cs              Iconos Material vectoriales (sin fuente externa)
├─ tests/DeemixClone.Core.Tests xUnit sobre net11.0
├─ installer/DeemixClone.iss   Inno Setup 7.1.1
└─ .github/workflows/net11.yml CI, empaquetado y Release
```

La separación Core/UI permite ejecutar las pruebas en macOS/Linux; la UI se compila con `EnableWindowsTargeting=true`.

## Tecnologías y versiones

| Componente | Versión |
|---|---|
| .NET SDK | 11.0.101 (global.json fija 11.0.100, `rollForward: latestFeature`) |
| Target frameworks | `net11.0` (Core, UI Avalonia y tests) |
| Lenguaje | C# 15 (`LangVersion 15.0`) |
| UI | Avalonia 12.2.1 (`net11.0`, `WinExe` en Windows) |
| Inno Setup | 7.1.1 x64, edición estable (28-oct-2026), SHA256 `8a5a6711…b3f0` |
| Pruebas | xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.13.0, xunit.runner.visualstudio 4.0.2 |

## Requisitos mínimos

- **PORTABLE / SETUP:** Windows 10 o superior, x64 o ARM64 según el paquete. Sin runtime previo.
- **Desarrollo:** SDK de .NET 11; para compilar la UI fuera de Windows, `EnableWindowsTargeting=true` (ya configurado). Para generar el instalador, Inno Setup 7.1.1 en Windows.
- Sin bases de datos ni servicios obligatorios en v1.0.0.

## Arquitecturas soportadas

| Artefacto | Arquitectura |
|---|---|
| `DeemixClone_v1.3.1_NET11_PORTABLE_ZERO_DEPENDENCIES.zip` | Windows x64 |
| `DeemixClone_v1.3.1_NET11_PORTABLE_ARM64_ZERO_DEPENDENCIES.zip` | Windows ARM64 |
| `DeemixClone_v1.3.1_NET11_SETUP_ZERO_DEPENDENCIES.exe` | Windows x64 |
| `DeemixClone_v1.3.1_NET11_MACOS_UNIVERSAL_ZERO_DEPENDENCIES.zip` | macOS universal (x86_64 + arm64, Apple Silicon/Intel) |

No se asume compatibilidad cruzada: cada paquete se publica con su `RuntimeIdentifier` y se valida por separado en CI (existencia, tamaño y firma PE). La ejecución funcional en Windows debe realizarse en el equipo de destino.

## Ausencia de runtimes adicionales

Todas las distribuciones Release usan `--self-contained true` y `PublishSingleFile=true`, con `IncludeNativeLibrariesForSelfExtract=true`. El ejecutable incorpora el runtime de .NET 11 y las bibliotecas nativas; no descarga nada durante la instalación. No se habilitó trimming agresivo ni Native AOT (Avalonia usa reflexión y recursos).

## Instalación

### Instalador

1. Descargar `DeemixClone_v1.3.1_NET11_SETUP_ZERO_DEPENDENCIES.exe`.
2. Verificar el SHA256 contra `checksums_sha256.txt`.
3. Ejecutar el instalador (requiere administrador).
4. Instalación silenciosa: `DeemixClone_v1.3.1_NET11_SETUP_ZERO_DEPENDENCIES.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART`.

### Portable

1. Descargar el ZIP de la arquitectura correcta.
2. Extraer y ejecutar `DeemixClone.exe`.
3. No requiere instalación ni permisos de administrador.

## Uso

- **Catálogo:** lista de pistas locales con título, artista, álbum y duración.
- **Descargas:** pegar un enlace/ISRC y usar *Agregar enlace* (se valida vacío y duplicados en cola). *Procesar siguiente* o *Procesar todas (multihilo)* copian archivos locales; la descarga remota no está implementada (ver brechas). Los botones de proceso se deshabilitan mientras hay una operación en curso y el cierre de la ventana la cancela.
- **Etiquetas:** seleccionar un MP3 y escribir etiquetas ID3v1.
- **Acerca de:** versión, target, rutas de datos y log.

## Compilación

Restauración:

```bash
dotnet restore DeemixClone.slnx
```

DEBUG (incluye PDB portable):

```bash
dotnet build DeemixClone.slnx -c Debug -warnaserror
```

RELEASE self-contained single-file:

```bash
dotnet publish src/DeemixClone.UI/DeemixClone.UI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts/publish/win-x64
dotnet publish src/DeemixClone.UI/DeemixClone.UI.csproj -c Release -r win-arm64 --self-contained true -p:PublishSingleFile=true -o artifacts/publish/win-arm64
```

Instalador (en Windows, con Inno Setup 7.1.1):

```powershell
& "$env:ISCC" installer\DeemixClone.iss
```

Artefactos generados por CI:

- `DeemixClone_v1.3.1_NET11_DEBUG.zip`
- `DeemixClone_v1.3.1_NET11_PORTABLE_ZERO_DEPENDENCIES.zip`
- `DeemixClone_v1.3.1_NET11_PORTABLE_ARM64_ZERO_DEPENDENCIES.zip`
- `DeemixClone_v1.3.1_NET11_SETUP_ZERO_DEPENDENCIES.exe`
- `checksums_sha256.txt`

## Pruebas

```bash
dotnet test tests/DeemixClone.Core.Tests/DeemixClone.Core.Tests.csproj -c Debug
dotnet format DeemixClone.slnx --verify-no-changes --no-restore
```

El pipeline bloquea el release si hay errores de compilación, advertencias (`-warnaserror`), fallos de formato o pruebas fallidas.

## Configuración y datos persistentes

Los datos se guardan fuera del directorio de instalación, en la carpeta de datos de usuario de la plataforma (`%APPDATA%\DeemixClone` en Windows, `~/Library/Application Support/DeemixClone` en macOS):

- `Downloads/` — archivos copiados por la cola.
- `deemixclone.log` — registro de eventos (fecha UTC, acción y resultado).

El instalador de Windows (setup) registra la ruta en `HKCU\Software\DeemixClone\DataDir`; la aplicación en sí no lee ni escribe el registro (en portable/macOS no existe esa clave). No se almacenan secretos en el código, los ZIPs ni el instalador.

## Base de datos y migraciones

No hay base de datos en v1.0.0: el catálogo es un conjunto de datos en memoria definido en `LocalCatalog`. No hay migraciones EF Core ni esquema que validar.

## Logs

`DataPaths.AppendLog` escribe cada acción relevante en `deemixclone.log`, con escritura sincronizada entre hilos y rotación al superar ~1 MB (queda `deemixclone.log.1`). Los fallos de log nunca bloquean la GUI: se muestran en la barra de estado y el error de log se descarta en silencio (la pestaña *Acerca de* es texto informativo, sin rutas).

## Seguridad

- El instalador se descarga en CI desde el release oficial de `jrsoftware/issrc` y se valida por SHA256 antes de usarse.
- Los artefactos publican `checksums_sha256.txt` generado con `Get-FileHash`.
- Sin credenciales embebidas. Las funciones que requieran claves externas no están incluidas en esta versión.

## Resolución de problemas

| Síntoma | Acción |
|---|---|
| El instalador pide .NET | No corresponde a esta versión; verificar SHA256 del artefacto. |
| La cola marca "Failed" | En v1.0.0 solo se procesan archivos locales; revisar la ruta. |
| "No hay elementos en cola" | Agregar primero un enlace. |
| Error al etiquetar | El archivo debe ser MP3 y los campos no superar 30 bytes ASCII. |
| Un enlace «no reconocido» al agregarlo | Se encola como `Unknown` y fallará al procesar si no es una ruta local válida; revisa que sea una URL Deezer/Spotify/Apple/YouTube válida o una ruta local existente. |

## Actualizaciones

El instalador escribe `HKCU\Software\DeemixClone\Version` (solo setup en Windows) y usa un `AppId` estable; conserva la carpeta de datos del usuario al actualizar.

## Desinstalación

Panel de Control → Aplicaciones → DeemixClone → Desinstalar, o el acceso *Desinstalar DeemixClone* del menú Inicio. La desinstalación no elimina los datos del usuario.

## Brechas funcionales

Funciones del proyecto React original **no incluidas** en v1.0.0: descarga remota desde Deezer/Spotify/Apple/YouTube, conversión FLAC/320 kbps, etiquetado Vorbis para FLAC, reproducción de MP3/FLAC, letras sincronizadas, gestión de cuentas, integración Gemini y vistas de álbumes/artistas/playlists. La descarga local, el catálogo y el etiquetado ID3v1 son implementaciones nuevas, no equivalentes completos de aquellas vistas.

## Historial de versiones

- **1.3.1** — Captura de errores global en la app .NET (excepciones del hilo de UI, tareas no observadas y no controladas) con registro en el log, y script `scripts/publish-artifacts.sh` que compila macOS universal + Windows x64/ARM64 en Debug y Release con logs por paso y resumen de fallo.
- **1.3.0** — Réplica de la GUI de Electron en Avalonia: sidebar de 7 secciones con iconos Material vectoriales, 3 temas (dark/light/purple) con los colores exactos del webui, buscador superior, barra lateral derecha de descargas plegable/redimensionable, y páginas Home/Search/Charts/Favorites/Link Analyzer/Settings/About.
- **1.2.5** (no publicada) — Avalonia 11.3.0 → 12.2.1 (compila 0 advertencias, 74/74 pruebas, app macOS verificada en ejecución).
- **1.2.4** — Sidebar Avalonia refinada: estilos hover/pressed a nivel presenter (el tema Fluent ya no pisa el acento del botón activo), ToggleButtons con mnemonics Alt+letra y Ctrl+1…5, foco al panel al navegar con teclado, estado seleccionado semántico, Descargas con scroll en ventanas bajas.
- **1.2.3** — Primera publicación de la sidebar reparada (mismo contenido que 1.2.4; 1.2.4 corrige el etiquetado de versión).
- **1.2.2** — Auditoría integral: cola de descargas atómica y cancelable (sin reprocesos ni copias parciales), parser de enlaces estricto por host, tags ID3v1 sin corrupción no-ASCII y solo .mp3, log sincronizado con rotación, instancia única, docs alineadas con el código; 74 pruebas.
- **1.2.1** — UI Avalonia única multiplataforma (tema oscuro azul/morado) para Windows y macOS, universal macOS en CI, descargas multihilo y ecualizador.
- **1.1.0** — Ecualizador peaking, descargas multihilo y app macOS Avalonia universal.
- **1.0.0** — Rewrite a .NET 11 / WinForms, Core multiplataforma, 34 pruebas, self-contained x64 y ARM64, instalador Inno Setup 7.1.1, CI y Release verificada.
- **0.x** — Versión React/TypeScript original (conservada en `backup/react-stable`).
