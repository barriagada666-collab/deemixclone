# Security policy & notes

## Reporting
This is a community fork (`barriagada666/deemix-gui`). Report vulnerabilities
privately to the fork owner via GitLab. Do not open public issues with
exploit details, credentials or ARL tokens.

## Hardening applied in v2026.12.8
- Session secret: `DEEMIX_SESSION_SECRET` env var, else a random per-process
  secret (previous hardcoded secret removed from source). Session cookie is
  `httpOnly` + `SameSite=Lax`; `Secure` is opt-in via `DEEMIX_COOKIE_SECURE=true`
  (default deployment is plain HTTP on loopback).
- TLS verification is never disabled (`rejectUnauthorized:false` removed);
  outbound checks use native `fetch` with timeouts.
- Static file serving is confined to the webui directory (traversal → 403).
- JSON/urlencoded bodies limited to 1 MB; security headers (CSP,
  `X-Content-Type-Options`, framing denial, referrer policy) on responses.
- Electron: `contextIsolation`, `sandbox`, `webSecurity`, no node integration
  in the renderer, whitelisted IPC channels with sender/argument checks,
  new-window/navigation restricted to validated local/http(s) targets,
  single-instance lock.
- No secrets, tokens or certificates are stored in the repository or in the
  distributed artifacts. Deezer ARLs are handled by the upstream deemix
  library's own storage in the user config folder.

## Residual risk accepted / documented
- The server binds to `127.0.0.1` by default; do not expose it to untrusted
  networks without a reverse proxy with authentication (supported via
  `--locationbase`).
- Dependencies are pinned by yarn.lock files; run `yarn audit` in each
  package for the current advisory state of transitive dependencies
  (upstream `deemix`/`deezer-js` are the latest published of their lines).
- macOS/Windows artifacts are unsigned in this release (no certificates);
  verify downloads against `checksums_sha256.txt`.
