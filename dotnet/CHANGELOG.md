# Changelog

Formato: [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/). Versiones: [Semantic Versioning](https://semver.org/lang/es/).

## [1.3.1] - 2026-12-10

### Added

- Captura centralizada de errores en la app: `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException` (marcada como observada) y `Dispatcher.UnhandledException` de Avalonia; se registran en el log de datos y en stderr sin enmascarar el error original.
- `scripts/publish-artifacts.sh [Debug|Release]`: publica Windows x64/ARM64 (single-file) y macOS universal (lipo) con logs por paso en `artifacts/logs/` y `BUILD_ERROR.log` con el resumen ante cualquier fallo.

## [1.3.0] - 2026-12-10

### Added

- Réplica en Avalonia de la GUI de Electron (`deemix-gui`):
  - Sidebar de navegación con las mismas 7 secciones (Inicio, Buscar, Charts, Favoritos, Analizar Enlaces, Ajustes, Acerca De), iconos Material Icons vectoriales extraídos del TTF original (sin dependencia de fuente), selector de 3 temas y modo delgado.
  - Buscador superior tipo `TheSearchBar` con Enter (busca o analiza enlaces según la página activa) y atajos Ctrl+F, Ctrl+B, Ctrl+1…7 y Alt+←/→.
  - Barra lateral derecha de descargas equivalente a `TheDownloadBar`: cola con estados, entrada de enlace, procesar siguiente/todas, abrir carpeta, limpiar y cancelar.
  - Páginas equivalentes a las del webui: Home (bienvenida + grids de playlists/álbumes), Search con pestañas Todo/Pistas/Álbumes/Artistas/Listas, Charts, Favorites con pestañas, Link Analyzer funcional con `LinkParser` (tabla tipo/ID/origen/archivo local), Settings (apariencia, ruta de descarga, descargas, etiquetas ID3v1, ecualizador, Spotify) y About (estado de red, versiones, enlaces, licencia).
  - Temas dark/light/purple con los valores HSL exactos de `webui/src/styles/css/base.css`.

### Changed

- UI reescrita en `MainWindow.axaml.cs` (shell) y `MainWindow.Pages.cs` (páginas), con paleta aplicada dinámicamente.

## [1.2.5] - 2026-12-10

### Changed

- Avalonia 11.3.0 → 12.2.1 (Avalonia.Desktop, Avalonia.Skia, Avalonia.Themes.Fluent). Compilación Release con `-warnaserror` sin advertencias, 74/74 pruebas y app macOS universal verificada en ejecución.

## [1.2.4] - 2026-12-09

### Fixed

- Sidebar Avalonia: los estilos hover/pressed del tema Fluent ya no borran el acento del botón activo (estilos a nivel ContentPresenter, también en botones de acción).
- Navegación por teclado: mnemonics Alt+letra, Ctrl+1…5 y foco al primer control del panel al activar con teclado.
- Estado seleccionado semántico (`ToggleButton.IsChecked`) y anuncio del título de sección a lectores de pantalla.
- `ShowPanel` valida el índice; arreglos dimensionados desde `SectionNames.Length`; versión/TFM derivados del ensamblado y del entorno; footer preciso («Sin runtime que instalar»).
- Panel Descargas dentro de `ScrollViewer` con lista acotada para ventanas bajas.

## [1.2.3] - 2026-12-09

### Fixed

- Sidebar Avalonia: el hover/pressed ya no borra el acento del botón activo (estilos a nivel ContentPresenter del tema Fluent, también para botones de acción).
- Navegación por teclado: mnemonics Alt+letra en las secciones, atajos Ctrl+1…5 y foco movido al primer control del panel al navegar con teclado.
- Estado seleccionado semántico con `ToggleButton.IsChecked` y anuncio del título de sección a lectores de pantalla (`AutomationLiveSetting.Polite`).
- `ShowPanel` valida el índice antes de tocar la UI; arreglos dimensionados desde `SectionNames.Length`; textos de versión/TFM derivados del ensamblado/entorno y footer preciso («Sin runtime que instalar»).
- Panel Descargas dentro de `ScrollViewer` con lista acotada para ventanas bajas.

## [1.2.2] - 2026-12-09

### Fixed (auditoría integral)

- `DownloadQueue`: `ProcessOne` reclama el ítem atómicamente (antes dos llamadas concurrentes duplicaban descargas); `ProcessAsync` reclama al hacer snapshot y rechaza ejecuciones concurrentes, con `CancellationToken` (lo no iniciado vuelve a `Queued`); `Clear()` invalida resultados huérfanos.
- `LocalFileDownloader`: mensajes separados (remoto no implementado vs. ruta local inexistente), destino único sin sobrescribir, auto-copia segura, copia a temporal + movimiento atómico y variante asíncrona cancelable.
- `MetadataTagger`: rechaza texto no-ASCII (antes se convertía en `?` en silencio) y extensiones distintas de `.mp3`; género ID3v1 corregido a 255; lectura en una sola apertura.
- `LinkParser`: parseo estricto por URI con allowlist exacta de hosts y validación de IDs (fuera falsos positivos `evil-deezer.com`, IDs truncados y `.mp3` remotos clasificados como locales).
- `DataPaths.AppendLog`: escritura sincronizada con reintentos y rotación a ~1 MB.
- `PeakingEqualizer`: `NaN`/infinito y tasas de muestreo inválidas se rechazan.
- UI: botones de proceso deshabilitados durante la operación, cancelación al cerrar la ventana, validación de enlace vacío/duplicado, etiquetas en segundo plano, instancia única y versión leída del ensamblado.
- Documentación alineada con el código (sin referencias a WinForms/WAV/registro/diálogos inexistentes).

### Added

- 25 pruebas de regresión de la auditoría (74 en total).

## [1.2.1] - 2026-12-09

### Changed

- Revisión de layout y textos de la UI Avalonia: paneles Catálogo y Descargas con `Grid` (listas en fila `*`) para que crezcan/encojan con la ventana sin desbordar; paneles Etiquetas, Ecualizador y Acerca de envueltos en `ScrollViewer` para ventanas bajas.
- Escala de espaciados unificada (márgenes 20, separación entre controles 12, tarjetas con padding 16) y ventana mínima reducida a 760×500.
- Etiquetas de campo sobre cada entrada (enlace, archivo MP3, título, artista, álbum), botones con texto uniforme sin glifos, y corrección de textos («pestaña» → «sección»). La cola muestra el nombre del archivo descargado para no desbordar en anchos reducidos.

## [1.2.0] - 2026-12-09

### Added

- UI Avalonia única multiplataforma en `DeemixClone.UI` (`net11.0`): sidebar de navegación, tema oscuro Fluent con paleta azul/morado (degradados `#0B1026`→`#25145E`→`#0E2A5C`, acentos `#6C5CE7`/`#00B4DB`), tarjetas redondeadas y botones de acento.
- Job `package-macos` en CI (`macos-latest`): publica `osx-arm64` y `osx-x64` single-file, crea el universal con `lipo` y lo adjunta a la GitHub Release con sus checksums.

### Changed

- La UI WinForms (`net11.0-windows`) y el proyecto separado `DeemixClone.Mac` se reemplazan por la aplicación Avalonia única; en Windows se publica como `WinExe` (sin consola) vía propiedad condicional por RID.
- Versión de la solución a `1.2.0`.

## [1.1.0] - 2026-12-09

### Added

- `PeakingEqualizer`: ecualizador de 3 bandas (filtros peaking biquad, ganancia en dB, neutro por defecto) en `DeemixClone.Core`, con pruebas dedicadas.
- Descargas multihilo: `DownloadQueue.ProcessAsync` procesa la cola en paralelo con límite de concurrencia (`SemaphoreSlim`) y acceso thread-safe; botón «Procesar todas (multihilo)» en la UI WinForms y en la GUI macOS.
- Aplicación macOS `DeemixClone.Mac` (Avalonia 11, `net11.0`): GUI completa con pestañas Catálogo, Descargas, Etiquetas ID3v1, Ecualizador y Acerca de, reutilizando el Core.
- Distribución macOS **universal zero-dependencies**: publicación single-file self-contained para `osx-arm64` y `osx-x64` fusionada con `lipo` (Mach-O universal x86_64 + arm64); no requiere Xcode completo ni workload `macos`, solo Command Line Tools.

### Changed

- Versión de la solución a `1.1.0` (`Directory.Build.props`, workflow, instalador Inno Setup y artefactos `DeemixClone_v1.1.0_…`).

## [1.0.0] - 2026-12-08

### Added

- Solución `DeemixClone.slnx` con tres proyectos: `DeemixClone.Core` (`net11.0`), `DeemixClone.UI` (`net11.0-windows` WinForms) y `DeemixClone.Core.Tests` (`net11.0`).
- `global.json` fijando SDK 11.0.100 con `rollForward: latestFeature`.
- `Directory.Build.props` (C# 15, nullable, warnings como errores, versión 1.0.0), `Directory.Build.targets` (configuraciones Debug/Release) y `Directory.Packages.props` (versiones NuGet centralizadas y estables). El Windows targeting se habilita en `src/DeemixClone.UI/DeemixClone.UI.csproj`.
- `LinkParser`: análisis de enlaces Deezer, Spotify, Apple Music, YouTube, ISRC y archivos directos.
- `LocalCatalog`, `DownloadQueue` con estados, `MetadataTagger` (ID3v1) y `DataPaths` (datos y logs persistentes).
- Interfaz WinForms con pestañas Catálogo, Descargas, Etiquetas, Reproductor y Acerca de.
- 34 pruebas unitarias y de regresión con xUnit (parser, cola, catálogo, etiquetado, rutas de datos y descarga local).
- Script `installer/DeemixClone.iss` para Inno Setup 7.1.1 x64 con instalación silenciosa, accesos directos, registro, desinstalador y preservación de datos.
- Workflow `.github/workflows/net11.yml`: restauración, análisis estático, Debug, Release, pruebas, publicación self-contained x64/ARM64, ZIPs, instalador, SHA256, validación y GitHub Release en tags `v*`.
- Documentación: README, CHANGELOG, RELEASE_NOTES.

### Changed

- Rewrite del proyecto React original a aplicación de escritorio .NET 11 (WinForms).
- Distribuciones self-contained y single-file, sin runtime externo ni Native AOT/trimming agresivo.

### Removed

- Código React/TypeScript/Vite de esta rama; conservado en `backup/react-stable`.

### Notes

- No se alteraron reglas de negocio previas porque el repositorio original no era un proyecto .NET; las funciones no replicadas se documentan en el README.
