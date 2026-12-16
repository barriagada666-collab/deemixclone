# Changelog

## Sin publicar

### Added
- Descarga de Spotify estilo spotDL integrada en la app (motor híbrido): usa
  `spotdl` si está instalado y, si no, `yt-dlp` + `ffmpeg` (`server/src/spotdl/`).
  Botón «Descargar desde YouTube» en listas de Spotify, panel de progreso con
  cancelación, motor configurable en Ajustes → Spotify y estado de las
  herramientas detectadas. Rutas personalizables con `SPOTDL_PATH`,
  `YTDLP_PATH` y `FFMPEG_PATH`.
- `yt-dlp` y `ffmpeg` portables incluidos en los instaladores (macOS universal
  y Windows x64): la descarga funciona sin instalar nada ni depender del
  `PATH`. `scripts/fetch-tools.js` los descarga con versión y SHA-256 fijados;
  en macOS `ffmpeg` se unifica con `lipo` en un binario universal.

### Fixed (general)
- El secreto de sesión se guarda en `session-secret` (permisos `600`) dentro de
  la carpeta de configuración, así las sesiones sobreviven a un reinicio y ya
  no aparece la advertencia en cada arranque.
- Las dependencias ya no usan `new Buffer()` (DEP0005): `patch-deps` sustituye
  las llamadas de `spotify-web-api-node` y `formidable` por `Buffer.from` /
  `Buffer.alloc`.

### Fixed (Spotify)
- Guardar ajustes ya no borra el client secret de Spotify ni `fallbackSearch`
  cuando el cliente no envía credenciales: antes se deshabilitaba Spotify y se
  borraba el secreto de `config.json`.
- El client secret y el access token de Spotify solo se envían a clientes
  locales: `/api/getSettings` y la difusión websocket de `updateSettings`
  filtran igual que `/api/connect`.
- `config.json` de Spotify se guarda con permisos `600`.
- Errores de la API de Spotify en listas ya no dejan la petición colgada y
  responden con un error estructurado; el paginado usa un helper común con
  protección contra bucles y offsets repetidos.
- `getUserSpotifyPlaylists` valida el motor y el usuario, y descarta entradas
  malformadas.

### Changed
- Dependencias menores al día: typescript-eslint 8.76, prettier 3.10.3,
  @babel/core 7.29.20, vue-i18n 11.5.1.

## v2026.12.19 — 2026-12-13 (regeneración de artefactos)

### Changed
- Artefactos del release regenerados desde `main` con todas las
  reparaciones de v2026.12.18 (incluidas las correcciones de i18n, tabs y
  navegación detectadas probando la app real) y la documentación al día.
- Sin cambios de código respecto a v2026.12.18: esta release re-empaqueta
  los mismos binarios verificados con el sello de versión actualizado.

## v2026.12.18 — 2026-12-13 (Vue 3 + mantenimiento)

### Changed (webui 2.0.0)
- Vue 2.7.16 → **Vue 3.5**, vue-router 3 → **4**, vuex 3 → **4**,
  vue-i18n 8 → **11** (Composition API, `Intl.PluralRules` sustituye la regla
  manual de pluralización en ruso), rollup-plugin-vue 4 → **6** +
  `@vue/compiler-sfc`, ESLint con `plugin:vue/vue3-recommended`.
- Migración de código: `createApp`/`createRouter`/`createWebHistory`/
  `createStore`/`createI18n`; bus de eventos propio (Vue 3 ya no lo trae) en
  lugar de `new Vue()` y de `$root.$on/$emit`; `hook:destroyed` → hooks
  `beforeUnmount`/`onUnmounted`; `$set`/`$delete` → asignación directa;
  `beforeDestroy` → `beforeUnmount`; `$listeners` → `$attrs`; `.native`
  eliminado; componentes funcionales convertidos a componentes normales;
  `$tc` → `$t` con plural; `emits` declarados en 8 componentes.

### Fixed
- El bundle se generaba como módulo ESM pero se cargaba con `<script>`
  clásico: sus declaraciones de nivel superior (p. ej. `addEventListener`)
  sobrescribían globals de `window`. Ahora se carga con `type="module"`.
- rollup: `vue()` debe ejecutarse antes de `commonjs()`; con el orden
  inverso los bloques virtuales de los SFC no se compilaban.
- Claves únicas para las ramas `v-if`/`v-else-if` en Tracklist y `<tbody>`
  faltante en la tabla de Errors (HTML válido).

### Fixed (probando la app real en navegador)
- Sincronización de las tablas de búsqueda: `$i18n.t` no existía en setup →
  `i18n.global.t`; lo mismo para todos los toasts (`app.js`, `favorites.js`).
- Cambio de idioma en Ajustes: asignación directa de `$i18n.locale` (con
  `.value` fallaba: en el componente el valor llega desenvuelto).
- `BaseTabs`/`BaseTab`: funciones de render migradas de la API de Vue 2
  (`ctx.data.attrs`) a Vue 3 (`h()` + `setup(attrs, slots)`).
- Bloques `<i18n path=...>` de vue-i18n 8 migrados a `<i18n-t :keypath=...>`.
- `will-navigate` compara el origen exacto con `new URL().origin`
  (`startsWith` aceptaba `http://127.0.0.1:6595.evil.com`).

### Verified
- 4/4 suites y 20 tests del webui; build de producción OK; ESLint 0
  errores y 0 advertencias (vue3-recommended).
- Prueba real en navegador contra el servidor embebido, sin errores de
  consola: login por ARL, las 7 páginas, búsqueda con resultados reales,
  analizador de enlaces con un álbum, descarga completa (17/17 pistas),
  barra de descargas, cambio de idioma y de tema.

### Mantenimiento adicional

### Changed
- Lockfiles actualizados en raíz, `server` y `webui` (`yarn upgrade` dentro de
  los rangos semver). Las migraciones mayores restantes (Vue 3, Express 5,
  Tailwind 4, Rollup 4…) siguen siendo deliberadamente no hechas, como se
  documenta más abajo.
- `nodemon-webpack-plugin` movido de `dependencies` a `devDependencies`
  (servidor): era la única herramienta de build en el árbol de producción.
- WebUI reformateada con el propio ESLint (`--fix`): 0 errores y **0
  advertencias** (antes ~3.2k de estilo). Sin cambios funcionales.
- `esbuild --log-level=warning` en el minificador del webui: elimina el aviso
  informativo de tamaño (>1 MB) manteniendo visibles los avisos reales.

### Verified
- Server: 7/7 suites, 27 tests, `tsc` 0 errores, ESLint 0 problemas, build OK.
- WebUI: 4/4 suites, 20 tests, ESLint 0 problemas, build OK.
- `yarn audit --groups dependencies`: servidor **0**. Raíz: 1 moderada
  (`glob` transitivo de `electron-window-state-manager`, sin mantenimiento;
  forzar glob 14 rompería rimraf 2). WebUI: avisos de tooling de build y de la
  línea Vue 2 EOL (`vue`, `vue-i18n` sin parche publicado); se resuelven con la
  migración a Vue 3, no con actualizaciones de parche.

## v2026.12.17 — 2026-12-11 (HREF crash fix)

### Fixed
- "Cannot read properties of undefined (reading 'HREF')" when downloading
  an album/playlist: deezer-js `map_track` read `track.MEDIA[0].HREF` and
  `track.EXPLICIT_TRACK_CONTENT.*` without guards. A `postinstall` patch
  (`server/scripts/patch-deps.js`, idempotent) fixes the dependency for
  every call site, including deemix internals; `getTracklist` also skips
  and logs a single unmappable track instead of failing the whole album.
- Queue-error toast shows a readable label instead of `undefined - ...`.

### Changed
- About page links point to the owner's repositories (GitHub
  barriagada666-collab/deemixclone, GitLab barriagada666/deemix-gui,
  webui fork).
- WebUI 1.10.0 with 7 new unit tests for download-link resolution.

## v2026.12.16 — 2026-12-10 (download-link repair + error capture)

### Fixed
- Album/playlist download links: Home, Favorites, Charts and artist
  releases now fall back to canonical Deezer URLs when the API payload
  has no `link`; the cover download overlay is hidden when no link
  exists and `sendAddToQueue` reports an error toast instead of
  failing silently.

### Added
- Error capture in every layer (debug and release):
  - Electron main process logs uncaught exceptions/rejections to
    `<userData>/logs/crash-YYYY-MM-DD.log` and keeps the GUI alive.
  - Embedded server registers process-level handlers that log instead
    of exiting.
  - `scripts/package-release.sh` tees the whole build to
    `release/<tag>/build.log` and writes `BUILD_ERROR.log` with the
    summary and last 100 lines on failure; the GitHub GUI workflow
    uploads those logs when a job fails.

## v2026.12.15 — 2026-12-10 (dependency refresh)

### Changed
- Electron 39.8.10 → **45.7.0** (app launched and verified over CDP:
  sidebar/theme/search all render, no errors).
- Jest 29 → **30** (server + webui), @types/jest 30, esbuild 0.25 →
  **0.28**, rimraf 5 → **6**, `ejs` 3 → **7**, `dotenv` 16 → **18**,
  `webpack-cli` 5 → **7**, `ws` 8.23.1 → 8.23.2, @types/node 22.20.8.
- `uuid` dependency removed: the request id uses Node's native
  `crypto.randomUUID()`.
- WebUI submodule updated to its latest `main`.

### Kept on the last compatible line (documented, not upgraded)
- Vue 2.7.16 (final Vue 2), vue-router 3, vue-i18n 8, vuex 3, Tailwind
  1.9.6, Rollup 2.80 and rollup-plugin-vue 4: their next majors are a
  framework rewrite (Vue 3, Tailwind 4 CSS-first config, Rollup 4 plugin
  set).
- Express 4.22.3 (Express 5 changes the wildcard routing syntax used by
  every API route), ESLint 8 (ESLint 9+ requires flat config), TypeScript
  5.9 (TS 7 is a new compiler generation), yargs 17 (yargs 18 is
  ESM-only), electron-context-menu 4.1.2 (v5 requires Node >= 24).

## v2026.12.14 — 2026-12-09 (orphan cleanup)

### Changed
- Removed orphan code and unused dependencies after a file-by-file
  reference scan (webui import graph: 0 unreferenced source files):
  `svg-country-flags` and `@babel/preset-env` (never used),
  `sendToServer`, four unused template-variable lists, `swing` un-exported,
  server `ROOT_DIR` un-exported, unused `Optional` type and
  `AlreadyInQueue` error class removed.
- Hardened the remaining per-user API routes (albums/artists/playlists/
  tracks) with JSON error responses, and validated websocket
  removeFromQueue payloads.

## v2026.12.13 — 2026-12-09 (version alignment)

### Changed
- WebUI package version aligned: 1.9.3 → 1.10.0 (the About page showed the
  stale upstream webui version next to the current GUI version).
- Repository version references audited across GitHub (deemixclone
  monorepo) and GitLab (deemix-gui + deemix-webui): tags, CI versions,
  installer metadata and docs now agree (GUI v2026.12.13 / .NET v1.2.4).
  The root `package.json` stays at `0.0.0` by design — packaging stamps
  the real version via `scripts/set-version.js`.

## v2026.12.12 — 2026-12-09 (visual/responsive fixes)

### Fixed
- Icon buttons in the download bar rendered raw ligature text
  (`font: inherit` overriding the Material Icons font).
- Responsive: sidebar auto-slims below 980px, download bar becomes a
  fixed drawer below 640px, content scrolls instead of clipping wide
  tables, search tabs wrap, settings groups wrap on narrow windows;
  Electron window minimum size 760x500.

## v2026.12.11 — 2026-12-09 (sidebar-focused fixes)

### Fixed
- Electron sidebar: localized ARIA labels, slim-mode tooltips, update
  dot positioning (expanded and slim), active state driven solely by
  the router (no desync on aborted navigations).
- Theme switching: `changing-theme` cleanup guaranteed via timeout
  fallback (the class previously could stick on every element forever).
- Download bar: keyboard-resizable separator (arrows, ARIA value,
  persisted width) and localized landmarks.

## v2026.12.10 — 2026-12-09 (integral audit fixes)

### Fixed (multi-agent audit)
- Backend: startQueue survives per-item failures (queue no longer dies or
  kills the process), cancellation during Spotify conversion honored,
  atomic queue-file writes, poisoned queue files no longer block startup.
- Backend: async error wrapper + JSON error middleware (no more hung
  requests / HTML 500s); retryDownload `data.lenght` typo (Spotify retry
  was dead); input validation on addToQueue/search/analyzeLink (host
  allowlist); sanitized user payloads (no license_token), loopback-only
  stored credentials, login.json 0600, session sweeping, ws guards.
- WebUI: QualityModal actually opens and can no longer trap the UI;
  socket reconnects with backoff and queues emits; dead socket listeners
  removed; download bar/queue-item leak and crash guards; conversion
  progress direction fixed; track previews stop on navigation and play()
  rejections are handled; context menu cleaned up (dead options removed,
  Escape/scroll close, focus management); stores validate payloads;
  toasts no longer race or disappear; ConfirmModal stub deleted.

## v2026.12.9 — 2026-12-09 (GUI navigation hotfix)

Hotfix release: v2026.12.8 shipped a broken sidebar/search stack
(Vue 2.7 `setup()` has no `ctx.root`, so the sidebar rendered no links
and Search/About/Artist/Favorites crashed during setup — caught by
driving the packaged UI over CDP; automated suites never rendered
those components).

### Fixed
- Sidebar/sections using `ctx.root` → `getCurrentInstance().proxy`;
  theme toggles are now keyboard-accessible buttons.
- Search: strict URL host validation, error/sequence handling in the
  search hooks (no more infinite spinners or stale results leaking
  across terms), searchbar keyboard handling modernized.
- Link Analyzer: loading/server-error states (unsupported vs failure
  are now distinguished), listener cleanup, partial-payload guards,
  and paste-to-analyze actually calls the API (dead socket event removed).
- Settings: login/logout/change-account survive transport failures,
  store-driven account switching, Clipboard API copy, dead code removed.
- About: live store watch instead of mount-time snapshot.
- Home/Charts/Favorites: fetch guards; download-all includes Spotify
  playlists; favorites refresh cannot spin forever.
- Tracklist: router→page payload race fixed via a payload cache +
  mount-time fetch; listeners cleaned up; Spotify selection download
  and reactive `selected` flags fixed.
- Backend routes: getChartTracks/getHome/getCharts/getUserFavorites
  answer JSON errors instead of hanging; search parameter validation;
  saveSettings reads the JSON body (was reading the query string);
  websocket frames validated.

Verified end-to-end by driving the Electron UI (sidebar navigation,
live search, link analyzer, charts, favorites, album tracklist,
about and settings all rendered correctly).

## v2026.12.8 — 2026-12-08 (GUI modernization release)

First modernized release of the complete deemix-gui application.
Last upstream release baseline: commits of 2022-12-14 (`5d447b6` gui,
`2d19ccc` webui). Full detail: [AUDIT.md](AUDIT.md).

### Changed (GUI stack)
- Electron 22 → 39.8.10; electron-builder 23 → 26.18; Node 22 packaging
  (`@yao-pkg/pkg` replaces archived `pkg`).
- WebUI: Vue 2.7.16 (native Composition API, `@vue/composition-api` removed),
  esbuild 0.25, Rollup 2.79, Jest 29, ESLint 8.57.
- Embedded server: TypeScript 5.9, Express 4.22, Jest 29, webpack 5.113,
  native `fetch` instead of the undeclared `got`.

### Fixed
- Test suite did not load (5/6 suites): repaired harness, routes, methods
  and payloads; live-network tests are now opt-in (`DEEMIX_LIVE_TESTS=1`).
- Session secret was hardcoded in source → env/ephemeral secret, secure cookie flags.
- TLS verification had been disabled (`rejectUnauthorized:false`) → restored.
- Path traversal in static file serving → confined to the webui folder (403).
- Electron `new-window` (removed API) → `setWindowOpenHandler`; navigation
  restricted to the local origin; `electron-context-menu` v4 ESM interop.
- `--singleuser` silently ignored; queue-file crash guards; `changeAccount`
  no longer crashes logged-out; packaged-app double-listen fixed.
- Missing `v-for` keys; unused dependencies removed (`ramda`, `ts-node*`,
  `dateformat`); undeclared `autoprefixer` now declared.

### Artifacts (GUI only, zero-dependency for the end user)
- macOS Universal (x64+arm64) DMG + ZIP
- Windows portable EXE + ZIP (x64)
- Windows setup EXE (NSIS, x64, autocontenido)
- Source ZIP + `checksums_sha256.txt`

### Known limitations
- macOS build is unsigned/not notarized (no certificates available).
- Windows artifacts were built on macOS; execution on a clean Windows
  machine was not verifiable in this environment (see QA_REPORT.md).
