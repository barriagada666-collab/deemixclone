import http, { Server } from 'http'
import path from 'path'
import fs from 'fs'
import express, { Application } from 'express'
import ejs from 'ejs'
import { Server as WsServer, OPEN as WsOpen } from 'ws'
import initDebug from 'debug'
// @ts-expect-error
import deemix from 'deemix'
import { registerMiddlewares } from './middlewares'
import indexRouter from './routes'
import { getErrorCb, getListeningCb } from './helpers/server-callbacks'
import { registerApis } from './routes/api/register'
import { registerWebsocket } from './websocket'
import { logger, removeOldLogs } from './helpers/logger'
import { stripSpotifySecret } from './helpers/client'
import { loadLoginCredentials } from './helpers/loginStorage'
import { Port, Listener } from './types'
import { DeemixApp } from './app'
import { normalizePort } from './helpers/port'
import { WEBUI_DIR } from './helpers/paths'
import { SpotdlEngine } from './spotdl/engine'

export class DeemixServer {
	host: string
	port: Port
	locationBase: string
	isSingleUser: boolean

	wss: WsServer
	app: Application
	server: Server
	deemixApp: DeemixApp
	spotdlEngine: SpotdlEngine

	constructor(host: string, port: string, locationBase: string, singleuser: boolean = false) {
		this.host = host
		this.port = normalizePort(port)
		this.locationBase = locationBase
		this.isSingleUser = singleuser

		this.wss = new WsServer({ noServer: true, maxPayload: 1_000_000 })
		this.app = express()
		this.server = http.createServer(this.app)

		const listener: Listener = {
			send: (key: string, data?: any) => {
				// REPAIR (#8): formatListener can throw on partial payloads and
				// client.send can throw on a closing socket — neither may
				// propagate into Downloader.start()/generateDownloadObject.
				try {
					const logLine = deemix.utils.formatListener(key, data)
					if (logLine) logger.info(logLine)
				} catch (e: any) {
					logger.error(`formatListener failed for ${key}: ${e?.message ?? e}`)
				}
				if (['downloadInfo', 'downloadWarn'].includes(key)) return
				this.wss.clients.forEach(client => {
					if (client.readyState !== WsOpen) return
					// REPAIR: updateSettings carries the Spotify credentials; a
					// browser on the LAN must get the client id but never the secret.
					let clientData = data
					if (key === 'updateSettings' && !(client as any).isLoopback) {
						clientData = { ...data, spotifySettings: stripSpotifySecret(data?.spotifySettings) }
					}
					let payload: string
					try {
						payload = JSON.stringify({ key, data: clientData })
					} catch {
						return
					}
					try {
						client.send(payload)
					} catch {
						client.terminate()
					}
				})
			}
		}

		this.deemixApp = new DeemixApp(listener)
		this.spotdlEngine = new SpotdlEngine({ deemix: this.deemixApp, listener })
		if (this.isSingleUser) loadLoginCredentials()
	}

	private static processHandlersRegistered = false

	/** Captura centralizada de errores del proceso (no termina la app). */
	private static registerProcessHandlers() {
		if (DeemixServer.processHandlersRegistered) return
		DeemixServer.processHandlersRegistered = true
		process.on('uncaughtException', (error: any) => {
			logger.error(`uncaughtException: ${error?.stack ?? error}`)
		})
		process.on('unhandledRejection', (reason: any) => {
			logger.error(`unhandledRejection: ${reason?.stack ?? reason}`)
		})
	}

	init() {
		DeemixServer.registerProcessHandlers()
		const debug = initDebug('deemix-gui:server')
		this.app.set('deemix', this.deemixApp)
		this.app.set('spotdl', this.spotdlEngine)
		this.app.set('isSingleUser', this.isSingleUser)

		/* === Middlewares === */
		registerMiddlewares(this.app)

		/* === Routes === */
		this.app.use('/', indexRouter)

		/* === APIs === */
		registerApis(this.app)

		/* === Fallback === */
		// Resolve a request path inside WEBUI_DIR only. The previous code did
		// `path.join(WEBUI_DIR, req.url.slice(...))`, which allowed `../`
		// sequences to escape the webui folder (path traversal).
		const serveWebuiFile = (relative: string) => (_req: any, res: any) => {
			let decoded: string
			try {
				decoded = decodeURIComponent(relative)
			} catch {
				return res.status(400).send('Bad request')
			}
			const resolved = path.resolve(WEBUI_DIR, '.' + decoded)
			if (resolved !== WEBUI_DIR && !resolved.startsWith(WEBUI_DIR + path.sep)) {
				return res.status(403).send('Forbidden')
			}
			return res.sendFile(resolved, (err: any) => {
				if (err && !res.headersSent) res.status(404).send('Not found')
			})
		}
		this.app.get('*/favicon.ico', (_, res) => {
			res.sendFile(path.join(WEBUI_DIR, 'favicon.ico'))
		})
		this.app.get('*/js/*', (req, res) => serveWebuiFile(req.url.slice(req.url.indexOf('/js/')))(req, res))
		this.app.get('*/fonts/*', (req, res) => serveWebuiFile(req.url.slice(req.url.indexOf('/fonts/')))(req, res))
		this.app.get('*/res/*', (req, res) => serveWebuiFile(req.url.slice(req.url.indexOf('/res/')))(req, res))
		this.app.get('*', (req, res) => {
			logger.debug(req.url)
			fs.readFile(path.join(WEBUI_DIR, 'index.ejs'), (err, html) => {
				if (err) {
					logger.error(`WebUI index.ejs not found (build the webui first): ${err.message}`)
					return res.status(500).send('WebUI not built. Run `yarn build-webui` first.')
				}
				return res.send(ejs.render(html.toString(), { locationBase: this.locationBase }))
			})
		})

		/* === Config === */
		this.app.set('port', this.port)

		/* === Server port === */
		if (process.env.NODE_ENV !== 'test') {
			this.server.listen({ port: this.port, host: this.host })
		}

		registerWebsocket(this.wss, this.deemixApp)

		/* === Server callbacks === */
		this.app.on('mount', a => {
			logger.info(a)
		})
		this.server.on('connect', () => {
			logger.info('Server connected')
		})
		this.server.on('upgrade', (request, socket, head) => {
			this.wss.handleUpgrade(request, socket, head, socket => {
				this.wss.emit('connection', socket, request)
			})
		})
		this.server.on('error', getErrorCb(this.port))
		this.server.on('listening', getListeningCb(this.server, debug))

		/* === Remove Old logs files === */
		removeOldLogs(5)
	}

	/** Graceful shutdown: stop accepting connections and close websockets. */
	async close(): Promise<void> {
		// REPAIR: never hang shutdown on keep-alive sockets or a stuck
		// download — bound the wait and force-close remaining connections.
		for (const client of this.wss.clients) client.terminate()
		await Promise.race([
			new Promise<void>(resolve => this.wss.close(() => resolve())),
			new Promise<void>(resolve => setTimeout(resolve, 2000))
		])
		if (this.server.listening) {
			const closed = new Promise<void>(resolve => this.server.close(() => resolve()))
			const killer = this.server as any
			if (typeof killer.closeAllConnections === 'function') killer.closeAllConnections()
			await Promise.race([closed, new Promise<void>(resolve => setTimeout(resolve, 2000))])
		}
	}
}
