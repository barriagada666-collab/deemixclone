// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { logger } from '../../../helpers/logger'

const path: ApiHandler['path'] = '/getUserPlaylists'

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]
	try {
		let data

		if (dz.logged_in) {
			const userID = dz.current_user.id
			data = await dz.gw.get_user_playlists(userID, { limit: -1 })
		} else {
			data = { error: 'notLoggedIn' }
		}
		res.send(data)
	} catch (e: any) {
		// REPAIR: answer JSON instead of hanging/failing the request.
		logger.error(e)
		res.status(500).send({ error: 'Could not load playlists' })
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
