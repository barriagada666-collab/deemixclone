import { ApiHandler } from '../../../types'
import { logger } from '../../../helpers/logger'
import { pageAll } from '../../../spotdl/spotify'

const path: ApiHandler['path'] = '/getUserSpotifyPlaylists'

const handler: ApiHandler['handler'] = async (req, res) => {
	const deemix = req.app.get('deemix')
	const spotify = deemix.plugins.spotify

	// `enabled` is set asynchronously by the plugin after the token grant; `sp`
	// can be undefined while that happens, so both must be checked.
	if (!spotify.enabled || !spotify.sp) {
		return res.send({ error: 'spotifyNotEnabled' })
	}

	const username = typeof req.query.spotifyUser === 'string' ? req.query.spotifyUser.trim() : ''
	if (!username) {
		return res.send({ error: 'wrongSpotifyUsername', username })
	}

	try {
		const firstPage = (await spotify.sp.getUserPlaylists(username)).body
		// REPAIR (#16): shared paging helper (page cap + non-advancing offset guard).
		const playlistList = await pageAll(firstPage, params => spotify.sp.getUserPlaylists(username, params))

		const data: any[] = []
		for (const playlist of playlistList) {
			if (!playlist || typeof playlist !== 'object') continue
			try {
				data.push(spotify._convertPlaylistStructure(playlist))
			} catch (e: any) {
				logger.error(`Skipping malformed Spotify playlist: ${e?.message ?? e}`)
			}
		}
		res.send(data)
	} catch (e: any) {
		// Without this, a failing Spotify call rejected inside an async handler
		// and Express 4 left the request hanging forever.
		logger.error(`Spotify user playlists failed: ${e?.message ?? e}`)
		res.send({ error: 'spotifyRequestFailed' })
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
