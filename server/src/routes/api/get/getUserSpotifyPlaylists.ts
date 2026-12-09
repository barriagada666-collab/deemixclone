import { ApiHandler } from '../../../types'

const path: ApiHandler['path'] = '/getUserSpotifyPlaylists'

const handler: ApiHandler['handler'] = async (req, res) => {
	let data
	const deemix = req.app.get('deemix')

	if (deemix.plugins.spotify.enabled) {
		const sp = deemix.plugins.spotify.sp
		const username = req.query.spotifyUser
		data = []
		let playlists
		try {
			playlists = await sp.getUserPlaylists(username)
		} catch {
			res.send({ error: 'wrongSpotifyUsername', username })
			return
		}
		playlists = playlists.body
		let playlistList = Array.isArray(playlists?.items) ? playlists.items : []
		// REPAIR (#16): page cap + non-advancing offset guard.
		let pages = 0
		let lastOffset = -1
		while (playlists?.next && pages < 50) {
			const regExec = /offset=(\d+)&limit=(\d+)/.exec(playlists.next)
			if (!regExec) break
			const offset = regExec[1]
			const limit = regExec[2]
			if (Number(offset) <= lastOffset) break
			lastOffset = Number(offset)
			pages++
			const newPlaylists = await sp.getUserPlaylists(username, { offset, limit })
			playlists = newPlaylists.body
			const nextItems = Array.isArray(playlists?.items) ? playlists.items : []
			playlistList = playlistList.concat(nextItems)
		}
		playlistList.forEach((playlist: any) => {
			data.push(deemix.plugins.spotify._convertPlaylistStructure(playlist))
		})
	} else {
		data = { error: 'spotifyNotEnabled' }
	}
	res.send(data)
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
