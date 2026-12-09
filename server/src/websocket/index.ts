import { Server as WsServer } from 'ws'

import { logger } from '../helpers/logger'
import { DeemixApp } from '../app'
import wsModules from './modules'

export const registerWebsocket = (wss: WsServer, deemix: DeemixApp) => {
	wss.on('connection', ws => {
		ws.on('error', (error: any) => logger.error(error))
		ws.on('message', message => {
			// REPAIR: a malformed frame must not throw inside the ws handler.
			let data: any
			try {
				data = JSON.parse(message.toString())
			} catch {
				logger.error('Ignoring malformed websocket message')
				return
			}

			wsModules.forEach(module => {
				if (data.key === module.eventName) {
					module.cb(data.data, ws, wss, deemix)
				}
			})
		})
	})

	wss.on('error', () => {
		logger.error('An error occurred to the WebSocket server.')
	})

	wss.on('close', () => {
		logger.info('Connection to the WebSocket server closed.')
	})
}
