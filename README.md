# deemixclone

Aplicación web para **descarga y gestión de música sin pérdida**, según la descripción del proyecto: descargador lossless, convertidor de enlaces de Deezer/Spotify/Apple Music, etiquetador de FLAC/320 kbps, cola de descargas por lotes y reproductor Hi-Fi integrado.

## Stack

- **React 19** + **TypeScript** con **Vite 8**.
- **Tailwind CSS 4**, **Lucide React** (iconos), **motion** (animaciones), **canvas-confetti**.
- **jszip** para empaquetado, **dotenv** y **@google/genai** para la integración con Gemini.
- Gestor de dependencias: **Bun** (`bun.lock` presente).

## Ejecución

```bash
bun install
bun run dev        # Vite en http://localhost:3000
```

Otros scripts disponibles:

```bash
bun run build      # compilación de producción
bun run preview    # servir el build
bun run lint       # tsc --noEmit
```

## Variables de entorno

Copiar `.env.example` a `.env`:

- `GEMINI_API_KEY`: clave para las llamadas a la API de Gemini (inyectada por AI Studio en el entorno original).
- `APP_URL`: URL pública donde se aloja la aplicación, usada para enlaces y callbacks.

## Estructura

```
src/App.tsx                        Aplicación principal
src/components/                    UI: biblioteca, álbumes, artistas, listas, cola de descargas,
                                   ecualizador, reproductor, editor de etiquetas, letras sincronizadas
src/services/deezerService.ts      Parseo de enlaces de Deezer/Spotify/Apple/YouTube e ISRC
src/services/audioEngine.ts        Motor de reproducción
src/services/downloadManager.ts    Gestión de descargas
src/data/musicCatalog.ts           Catálogo inicial de música
src/types/index.ts                 Tipos compartidos
```

La interfaz trabaja con un catálogo inicial de ejemplo; las funciones de IA dependen de `GEMINI_API_KEY`.
