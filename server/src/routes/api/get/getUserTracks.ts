// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { logger } from '../../../helpers/logger'

const path: ApiHandler['path'] = '/getUserTracks'

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]
	try {
		let data

		if (dz.logged_in) {
			data = await dz.gw.get_my_favorite_tracks({ limit: -1 })
		} else {
			data = { error: 'notLoggedIn' }
		}
		res.send(data)
	} catch (e: any) {
		// REPAIR: answer JSON instead of hanging/failing the request.
		logger.error(e)
		res.status(500).send({ error: 'Could not load tracks' })
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
