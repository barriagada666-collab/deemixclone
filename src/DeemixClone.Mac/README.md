# DeemixClone — macOS (M1, universal)

Distribución nativa de **DeemixClone** para Apple Silicon (Mac M1/M2/M3/M4) e Intel, construida con **.NET 11** y **Avalonia 11**, auto-contenida (zero dependencias) y empaquetada como ejecutable **single-file universal** (x86_64 + arm64).

El proyecto usa TFM `net11.0` con RIDs `osx-arm64` / `osx-x64` (Avalonia.Desktop es multiplataforma), por lo que **no requiere Xcode completo ni la workload `macos`**: basta el .NET SDK 11 y las Command Line Tools de macOS (`lipo`).

## Requisitos

- macOS (Apple Silicon recomendado) con Command Line Tools: `xcode-select --install`
- .NET SDK 11 (`~/.dotnet11` o instalación global)

## Compilar

```bash
export DOTNET_ROOT=/Users/borisarriagada/.dotnet11
export PATH="$DOTNET_ROOT:$PATH"
dotnet build src/DeemixClone.Mac/DeemixClone.Mac.csproj -c Release -r osx-arm64 --self-contained true
```

## Publicar ejecutable universal zero-dependency (single-file)

```bash
export DOTNET_ROOT=/Users/borisarriagada/.dotnet11
export PATH="$DOTNET_ROOT:$PATH"

dotnet publish src/DeemixClone.Mac/DeemixClone.Mac.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -o artifacts/macos/arm64
dotnet publish src/DeemixClone.Mac/DeemixClone.Mac.csproj -c Release -r osx-x64 --self-contained true -p:PublishSingleFile=true -o artifacts/macos/x64

mkdir -p artifacts/macos/universal
lipo -create -output artifacts/macos/universal/DeemixClone artifacts/macos/arm64/DeemixClone artifacts/macos/x64/DeemixClone
lipo -info artifacts/macos/universal/DeemixClone   # x86_64 arm64
```

El binario resultante (`artifacts/macos/universal/DeemixClone`) es un ejecutable **universal** (x86_64 + arm64) auto-contenido con el runtime de .NET 11 embebido: **zero dependencias** (no requiere .NET Runtime instalado).

## Estructura

- `DeemixClone.Mac.csproj` — proyecto Avalonia `net11.0`, self-contained, single-file.
- `App.axaml(.cs)` / `Program.cs` / `MainWindow.axaml(.cs)` — arranque Avalonia + ventana principal.
- Referencia al Core: `DeemixClone.Core` (catálogo, cola de descargas multihilo, ecualizador, etiquetas, etc.).
