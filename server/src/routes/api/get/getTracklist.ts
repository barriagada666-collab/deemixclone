// @ts-expect-error
import { Deezer, utils as dzUtils } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { logger } from '../../../helpers/logger'

const path: ApiHandler['path'] = '/getTracklist'

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]
	const deemix = req.app.get('deemix')

	const list_id = String(req.query.id ?? '')
	const list_type = String(req.query.type ?? '')

	// REPAIR (#6): allowlist the type — it is used for dynamic dispatch below.
	const ALLOWED_TYPES = ['artist', 'album', 'playlist', 'spotifyplaylist', 'spotify_playlist']
	if (!list_id || !ALLOWED_TYPES.includes(list_type)) {
		return res.status(400).send({ error: 'Invalid tracklist type or id' })
	}
	switch (list_type) {
		case 'artist': {
			const artistAPI = await dz.api.get_artist(list_id)
			artistAPI.releases = await dz.gw.get_artist_discography_tabs(list_id, { limit: 100 })
			res.send(artistAPI)
			break
		}
		case 'spotifyplaylist':
		case 'spotify_playlist': {
			if (!deemix.plugins.spotify.enabled) {
				res.send({
					collaborative: false,
					description: '',
					external_urls: { spotify: null },
					followers: { total: 0, href: null },
					id: null,
					images: [],
					name: 'Something went wrong',
					owner: {
						display_name: 'Error',
						id: null
					},
					public: true,
					tracks: [],
					type: 'playlist',
					uri: null
				})
				break
			}
			const sp = deemix.plugins.spotify.sp
			let playlist = await sp.getPlaylist(list_id)
			playlist = playlist.body
			let tracklist = Array.isArray(playlist?.tracks?.items) ? playlist.tracks.items : []
			// REPAIR (#6/#16): page cap + null-safe offset parsing (a repeated
			// `next` URL previously looped forever).
			let pages = 0
			let lastOffset = -1
			while (playlist?.tracks?.next && pages < 50) {
				const regExec = /offset=(\d+)&limit=(\d+)/.exec(playlist.tracks.next)
				if (!regExec) break
				const offset = regExec[1]
				const limit = regExec[2]
				if (Number(offset) <= lastOffset) break
				lastOffset = Number(offset)
				pages++
				const playlistTracks = await sp.getPlaylistTracks(list_id, { offset, limit })
				playlist.tracks = playlistTracks.body
				const nextItems = Array.isArray(playlist?.tracks?.items) ? playlist.tracks.items : []
				tracklist = tracklist.concat(nextItems)
			}
			tracklist = tracklist
				.map((item: any) => item?.track)
				.filter((track: any) => track && typeof track === 'object')
				.map((track: any) => ({ ...track, selected: false }))
			playlist.tracks = tracklist
			res.send(playlist)
			break
		}
		default: {
			let releaseAPI, releaseTracksAPI
			try {
				releaseAPI = await dz.api[`get_${list_type}`](list_id)
				releaseTracksAPI = await dz.api[`get_${list_type}_tracks`](list_id)
				releaseTracksAPI = releaseTracksAPI.data
			} catch {
				if (list_type === 'playlist') {
					releaseAPI = dzUtils.map_playlist(await (await dz.gw.get_playlist_page(list_id)).DATA)
					releaseTracksAPI = await dz.gw.get_playlist_tracks(list_id)
				} else {
					releaseAPI = {}
					releaseTracksAPI = []
				}
			}

			const tracks: any[] = []
			const safeTracks = Array.isArray(releaseTracksAPI) ? releaseTracksAPI.filter(Boolean) : []
			const showdiscs =
				list_type === 'album' && safeTracks.length > 0 && safeTracks[safeTracks.length - 1].disk_number !== 1
			let current_disk = 0

			safeTracks.forEach((track: any) => {
				if (track.SNG_ID) {
					try {
						track = dzUtils.map_track(track)
					} catch (e: any) {
						// REPAIR: una pista sin media hacía abortar todo el álbum
						// ("Cannot read properties of undefined (reading 'HREF')").
						logger.error(`Skipping unmappable track ${track.SNG_ID}: ${e?.message ?? e}`)
						return
					}
				}
				if (showdiscs && parseInt(track.disk_number) !== current_disk) {
					current_disk = parseInt(track.disk_number)
					tracks.push({ type: 'disc_separator', number: current_disk })
				}
				track.selected = false
				tracks.push(track)
			})
			releaseAPI.tracks = tracks
			res.send(releaseAPI)
			break
		}
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
