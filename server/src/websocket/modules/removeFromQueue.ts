import { Server as WsServer } from 'ws'
import { logger } from '../../helpers/logger'
import { DeemixApp } from '../../app'

const eventName = 'removeFromQueue'

const cb = (data: any, __: any, ___: WsServer, deemix: DeemixApp) => {
	// REPAIR: only a single string uuid is a valid cancel request.
	if (typeof data !== 'string' || !data) {
		logger.error('removeFromQueue ignored: invalid uuid payload')
		return
	}
	deemix.cancelDownload(data)
	logger.info(`Cancelled ${data}`)
}

export default { eventName, cb }
