# Changelog

Formato: [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/). Versiones: [Semantic Versioning](https://semver.org/lang/es/).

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
