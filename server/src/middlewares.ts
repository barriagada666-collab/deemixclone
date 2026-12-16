import crypto from 'crypto'
import fs from 'fs'
import path from 'path'
import type { Application } from 'express'
import express from 'express'
import logger from 'morgan'
import cookieParser from 'cookie-parser'
import session from 'express-session'

import { WEBUI_DIR } from './helpers/paths'
import { logger as winstonLogger } from './helpers/logger'
import { configFolder, touchSessionDZ } from './app'

const MemoryStore = require('memorystore')(session)

declare module 'express-session' {
	export interface SessionData {
		dz: any
	}
}

// The session secret used to be hardcoded in source ("Shoo, its a secret!"),
// which let anyone forge session cookies for any deployment. Prefer an
// explicit env var; otherwise keep a random secret in the config folder
// (chmod 600) so sessions survive restarts. Only an unwritable config folder
// falls back to an ephemeral per-process secret.
function resolveSessionSecret(): string {
	if (process.env.DEEMIX_SESSION_SECRET) return process.env.DEEMIX_SESSION_SECRET
	const file = path.join(configFolder, 'session-secret')
	try {
		const stored = fs.existsSync(file) ? fs.readFileSync(file, 'utf8').trim() : ''
		if (stored.length >= 32) return stored
		const secret = crypto.randomBytes(32).toString('hex')
		fs.mkdirSync(configFolder, { recursive: true })
		fs.writeFileSync(file, secret, { mode: 0o600 })
		// Read back: if another instance wrote first, both end up using its value.
		return fs.readFileSync(file, 'utf8').trim() || secret
	} catch {
		winstonLogger.warn(
			`Could not persist the session secret in ${file}; using an ephemeral one (logins will not survive a restart)`
		)
		return crypto.randomBytes(32).toString('hex')
	}
}

export function registerMiddlewares(app: Application) {
	app.use(express.json({ limit: '1mb' }))
	app.use(express.urlencoded({ extended: false, limit: '1mb' }))
	app.use(cookieParser())
	app.use(
		// @ts-expect-error express-session 1.18 types mismatch app.use overloads
		session({
			store: new MemoryStore({
				checkPeriod: 86400000 // prune expired entries every 24h
			}),
			secret: resolveSessionSecret(),
			resave: false,
			// Handlers keep per-session Deezer objects in a module-level map
			// keyed by session id, so the cookie must be issued on first hit.
			saveUninitialized: true,
			cookie: {
				httpOnly: true,
				sameSite: 'lax',
				// The server is plain HTTP on localhost by default; only mark
				// the cookie Secure when explicitly serving over HTTPS.
				secure: process.env.DEEMIX_COOKIE_SECURE === 'true'
			}
		})
	)

	// Minimal security headers (avoids a helmet dependency for 4 headers).
	app.use((_, res, next) => {
		res.setHeader('X-Content-Type-Options', 'nosniff')
		res.setHeader('X-Frame-Options', 'DENY')
		res.setHeader('Referrer-Policy', 'no-referrer')
		res.setHeader(
			'Content-Security-Policy',
			"default-src 'self' 'unsafe-inline' 'unsafe-eval' data: blob: https: ws: wss:; img-src 'self' data: blob: https:; media-src 'self' blob: https:"
		)
		next()
	})

	// REPAIR (#10): keep sessionDZ last-seen timestamps fresh for sweeping.
	app.use((req, _res, next) => {
		touchSessionDZ(req.sessionID)
		next()
	})

	app.use(express.static(WEBUI_DIR))

	if (process.env.NODE_ENV === 'development') {
		app.use(logger('dev'))
	}
}
