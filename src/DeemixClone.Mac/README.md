# DeemixClone — macOS (M1, universal)

Distribución nativa de **DeemixClone** para Apple Silicon (Mac M1/M2/M3/M4), construida con **.NET 11** (`net11.0-macos`) y **Avalonia 11**, auto-contenida (zero dependencias externas) y empaquetada como ejecutable **single-file universal** (x64 + arm64).

## Requisitos

- macOS con Xcode instalado (Apple Silicon recomendado).
- .NET SDK 11 (`~/.dotnet11` o instalación global) con la carga de trabajo `macos`:
  ```bash
  dotnet workload install macos
  ```

## Compilar

```bash
export DOTNET_ROOT=/Users/borisarriagada/.dotnet11
export PATH="$DOTNET_ROOT:$PATH"
dotnet build src/DeemixClone.Mac/DeemixClone.Mac.csproj -c Release
```

## Publicar ejecutable universal zero-dependency (single-file)

```bash
export DOTNET_ROOT=/Users/borisarriagada/.dotnet11
export PATH="$DOTNET_ROOT:$PATH"

dotnet publish src/DeemixClone.Mac/DeemixClone.Mac.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -o artifacts/macos/arm64
dotnet publish src/DeemixClone.Mac/DeemixClone.Mac.csproj -c Release -r osx-x64 --self-contained true -p:PublishSingleFile=true -o artifacts/macos/x64

mkdir -p artifacts/macos/universal
cp artifacts/macos/arm64/DeemixClone artifacts/macos/universal/DeemixClone
lipo -create -output artifacts/macos/universal/DeemixClone artifacts/macos/arm64/DeemixClone artifacts/macos/x64/DeemixClone
```

El binario resultante (`artifacts/macos/universal/DeemixClone`) es un ejecutable **universal** (x86_64 + arm64) auto-contenido con el runtime de .NET 11 embebido: **zero dependencias** (no requiere .NET Runtime instalado ni conectividad de red para ejecutarse).

## Estructura

- `DeemixClone.Mac.csproj` — proyecto Avalonia `net11.0-macos`, self-contained, single-file.
- `App.axaml(.cs)` / `Program.cs` / `MainWindow.axaml(.cs)` — arranque Avalonia + ventana principal.
- Referencia al Core: `DeemixClone.Core` (lógica de catálogo, descargas, ecualizador, etiquetas, etc.).
