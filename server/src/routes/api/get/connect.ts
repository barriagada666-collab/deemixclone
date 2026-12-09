// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { logger } from '../../../helpers/logger'
import { getLoginCredentials } from '../../../helpers/loginStorage'
import { sessionDZ, deemixVersion, currentVersion, sanitizeUser } from '../../../app'

const path: ApiHandler['path'] = '/connect'
let update: any = null

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]
	const deemix = req.app.get('deemix')
	const isSingleUser = req.app.get('isSingleUser')

	if (!update) {
		logger.info(`Currently running deemix-gui version ${currentVersion}`)
		logger.info(`deemix-lib version ${deemixVersion}`)
		update = {
			currentCommit: currentVersion,
			deemixVersion
		}
	}

	const isLoopback =
		req.ip === '127.0.0.1' ||
		req.ip === '::1' ||
		req.ip === '::ffff:127.0.0.1' ||
		req.socket?.remoteAddress === '127.0.0.1' ||
		req.socket?.remoteAddress === '::1'

	const result: any = {
		update,
		autologin: !dz.logged_in,
		// REPAIR (#14): never send license_token/internal user fields.
		currentUser: sanitizeUser(dz.current_user),
		deezerAvailable: await deemix.isDeezerAvailable(),
		spotifyEnabled: deemix.plugins.spotify.enabled,
		settingsData: deemix.getSettings()
	}

	// REPAIR (#14): off-loopback, the Spotify client secret is never exposed.
	if (!isLoopback && result.settingsData?.spotifySettings) {
		result.settingsData = JSON.parse(JSON.stringify(result.settingsData))
		delete result.settingsData.spotifySettings.clientSecret
	}

	// REPAIR (#14): stored ARL/accessToken are only handed to loopback clients.
	if (isSingleUser && result.autologin && isLoopback) result.singleUser = getLoginCredentials()

	if (result.settingsData.settings.autoCheckForUpdates) result.checkForUpdates = true

	const queue = deemix.getQueue()

	if (Object.keys(queue.queue).length > 0) {
		result.queue = queue
	}

	res.send(result)
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
