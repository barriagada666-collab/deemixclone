# DeemixClone

Aplicación de escritorio para descarga y gestión de música, reescrita en **.NET 11** a partir del proyecto original `deemixclone` (React 19 + TypeScript + Vite 8). Esta rama (`migration/net11`) constituye la versión **v1.2.1** y conserva la versión React estable en la rama `backup/react-stable`.

## Descripción

DeemixClone ofrece un catálogo local, cola de descargas, etiquetado ID3v1 de MP3 y un reproductor WAV básico. Las distribuciones **Release** son **self-contained** y **single-file**: no requieren instalar .NET Runtime ni Desktop Runtime. El ZIP DEBUG incluye símbolos y no es single-file.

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
| UI | Windows Forms (`UseWindowsForms=true`) |
| Inno Setup | 7.1.1 x64, edición estable (28-oct-2026), SHA256 `8a5a6711…b3f0` |
| Pruebas | xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.13.0, xunit.runner.visualstudio 4.0.2 |

## Requisitos mínimos

- **PORTABLE / SETUP:** Windows 10 o superior, x64 o ARM64 según el paquete. Sin runtime previo.
- **Desarrollo:** SDK de .NET 11; para compilar la UI fuera de Windows, `EnableWindowsTargeting=true` (ya configurado). Para generar el instalador, Inno Setup 7.1.1 en Windows.
- Sin bases de datos ni servicios obligatorios en v1.0.0.

## Arquitecturas soportadas

| Artefacto | Arquitectura |
|---|---|
| `DeemixClone_v1.2.1_NET11_PORTABLE_ZERO_DEPENDENCIES.zip` | Windows x64 |
| `DeemixClone_v1.2.1_NET11_PORTABLE_ARM64_ZERO_DEPENDENCIES.zip` | Windows ARM64 |
| `DeemixClone_v1.2.1_NET11_SETUP_ZERO_DEPENDENCIES.exe` | Windows x64 |
| `DeemixClone_v1.2.1_NET11_MACOS_UNIVERSAL_ZERO_DEPENDENCIES.zip` | macOS universal (x86_64 + arm64, Apple Silicon/Intel) |

No se asume compatibilidad cruzada: cada paquete se publica con su `RuntimeIdentifier` y se valida por separado en CI (existencia, tamaño y firma PE). La ejecución funcional en Windows debe realizarse en el equipo de destino.

## Ausencia de runtimes adicionales

Todas las distribuciones Release usan `--self-contained true` y `PublishSingleFile=true`, con `IncludeNativeLibrariesForSelfExtract=true`. El ejecutable incorpora el runtime de .NET 11 y las bibliotecas nativas; no descarga nada durante la instalación. No se habilitó trimming agresivo ni Native AOT (Avalonia usa reflexión y recursos).

## Instalación

### Instalador

1. Descargar `DeemixClone_v1.2.1_NET11_SETUP_ZERO_DEPENDENCIES.exe`.
2. Verificar el SHA256 contra `checksums_sha256.txt`.
3. Ejecutar el instalador (requiere administrador).
4. Instalación silenciosa: `DeemixClone_v1.2.1_NET11_SETUP_ZERO_DEPENDENCIES.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART`.

### Portable

1. Descargar el ZIP de la arquitectura correcta.
2. Extraer y ejecutar `DeemixClone.exe`.
3. No requiere instalación ni permisos de administrador.

## Uso

- **Catálogo:** lista de pistas locales con título, artista, álbum y duración.
- **Descargas:** pegar un enlace/ISRC y usar *Agregar enlace*. *Procesar siguiente* copia archivos locales; la descarga remota no está implementada en v1.0.0 (ver brechas).
- **Etiquetas:** seleccionar un MP3 y escribir etiquetas ID3v1.
- **Reproductor:** seleccionar un WAV y reproducir/detener.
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

- `DeemixClone_v1.2.1_NET11_DEBUG.zip`
- `DeemixClone_v1.2.1_NET11_PORTABLE_ZERO_DEPENDENCIES.zip`
- `DeemixClone_v1.2.1_NET11_PORTABLE_ARM64_ZERO_DEPENDENCIES.zip`
- `DeemixClone_v1.2.1_NET11_SETUP_ZERO_DEPENDENCIES.exe`
- `checksums_sha256.txt`

## Pruebas

```bash
dotnet test tests/DeemixClone.Core.Tests/DeemixClone.Core.Tests.csproj -c Debug
dotnet format DeemixClone.slnx --verify-no-changes --no-restore
```

El pipeline bloquea el release si hay errores de compilación, advertencias (`-warnaserror`), fallos de formato o pruebas fallidas.

## Configuración y datos persistentes

Los datos se guardan fuera del directorio de instalación, en `%APPDATA%\DeemixClone`:

- `Downloads/` — archivos copiados por la cola.
- `deemixclone.log` — registro de eventos (fecha UTC, acción y resultado).

La ruta se registra en `HKCU\Software\DeemixClone\DataDir`. No se almacenan secretos en el código, los ZIPs ni el instalador.

## Base de datos y migraciones

No hay base de datos en v1.0.0: el catálogo es un conjunto de datos en memoria definido en `LocalCatalog`. No hay migraciones EF Core ni esquema que validar.

## Logs

`DataPaths.AppendLog` escribe cada acción relevante en `deemixclone.log`. Si la carpeta de datos no se puede crear, la aplicación muestra el error en un cuadro de diálogo en las operaciones y en la pestaña *Acerca de* indica `No disponible: ...`.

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
| El reproductor no suena | Solo se admite WAV con `SoundPlayer`. |

## Actualizaciones

El registro `HKCU\Software\DeemixClone\Version` permite detectar versiones instaladas. El instalador usa un `AppId` estable y conserva `%APPDATA%\DeemixClone` al actualizar.

## Desinstalación

Panel de Control → Aplicaciones → DeemixClone → Desinstalar, o el acceso *Desinstalar DeemixClone* del menú Inicio. La desinstalación no elimina los datos del usuario.

## Brechas funcionales

Funciones del proyecto React original **no incluidas** en v1.0.0: descarga remota desde Deezer/Spotify/Apple/YouTube, conversión FLAC/320 kbps, etiquetado Vorbis para FLAC, reproducción de MP3/FLAC, ecualizador, letras sincronizadas, gestión de cuentas, integración Gemini y vistas de álbumes/artistas/playlists. La descarga local, el catálogo y el etiquetado ID3v1 son implementaciones nuevas, no equivalentes completos de aquellas vistas.

## Historial de versiones

- **1.2.1** — UI Avalonia única multiplataforma (tema oscuro azul/morado) para Windows y macOS, universal macOS en CI, descargas multihilo y ecualizador.
- **1.1.0** — Ecualizador peaking, descargas multihilo y app macOS Avalonia universal.
- **1.0.0** — Rewrite a .NET 11 / WinForms, Core multiplataforma, 34 pruebas, self-contained x64 y ARM64, instalador Inno Setup 7.1.1, CI y Release verificada.
- **0.x** — Versión React/TypeScript original (conservada en `backup/react-stable`).
