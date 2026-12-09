// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'

const path: ApiHandler['path'] = '/search'

const emptyResult = {
	data: [],
	total: 0,
	type: '',
	error: ''
}

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]

	const term = typeof req.query.term === 'string' ? req.query.term.trim() : ''
	const type = typeof req.query.type === 'string' ? req.query.type : ''
	// REPAIR: missing params became NaN and were passed to the Deezer API.
	const parsedStart = parseInt(String(req.query.start), 10)
	const parsedNb = parseInt(String(req.query.nb), 10)
	const start = Number.isFinite(parsedStart) && parsedStart >= 0 ? parsedStart : 0
	const nb = Number.isFinite(parsedNb) && parsedNb >= 1 ? Math.min(parsedNb, 100) : 30

	if (!term) {
		return res.status(400).send({ data: [], total: 0, type, error: 'Missing term' })
	}

	let data

	try {
		switch (type) {
			case 'track':
				data = await dz.api.search_track(term, { limit: nb, index: start })
				break
			case 'album':
				data = await dz.api.search_album(term, { limit: nb, index: start })
				break
			case 'artist':
				data = await dz.api.search_artist(term, { limit: nb, index: start })
				break
			case 'playlist':
				data = await dz.api.search_playlist(term, { limit: nb, index: start })
				break
			case 'radio':
				data = await dz.api.search_radio(term, { limit: nb, index: start })
				break
			case 'user':
				data = await dz.api.search_user(term, { limit: nb, index: start })
				break
			default:
				data = await dz.api.search(term, { limit: nb, index: start })
				break
		}
	} catch (e: any) {
		data = { ...emptyResult }
		data.error = e.message
	}

	data.type = type
	res.send(data)
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
