import { ApiHandler } from '../../../types'
import { isLoopbackRequest, stripSpotifySecret } from '../../../helpers/client'

const path: ApiHandler['path'] = '/getSettings'

const handler: ApiHandler['handler'] = (req, res) => {
	const deemix = req.app.get('deemix')
	const settingsData = deemix.getSettings()
	// REPAIR: /connect already hid the Spotify client secret from non-loopback
	// clients, but this route handed it out to anyone on the network.
	if (!isLoopbackRequest(req) && settingsData?.spotifySettings) {
		settingsData.spotifySettings = stripSpotifySecret(settingsData.spotifySettings)
	}
	res.send(settingsData)
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
