// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { logger } from '../../../helpers/logger'

const path: ApiHandler['path'] = '/getHome'

let homeCache: any

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]

	try {
		// REPAIR: a failed fetch must answer 500 JSON and must not poison the
		// cache (previously the async throw hung the request in Express 4).
		if (!homeCache) {
			homeCache = await dz.api.get_chart(0, { limit: 30 })
		}
		res.send(homeCache)
	} catch (e: any) {
		logger.error(e)
		res.status(500).send({ error: 'Could not load home data' })
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
