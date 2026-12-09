import { RequestHandler } from 'express'
// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'

import { isObjectEmpy } from '../../../helpers/primitive-checks'
import { BadRequestError, isBadRequestError } from '../../../helpers/errors'
import { logger } from '../../../helpers/logger'

export interface RawChartTracksQuery {
	id: string
	index?: number
	limit?: number
}

const path: ApiHandler['path'] = '/getChartTracks'

const handler: RequestHandler<{}, {}, {}, RawChartTracksQuery> = async (req, res) => {
	try {
		if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
		const dz = sessionDZ[req.session.id]

		if (isObjectEmpy(req.query) || !req.query.id) {
			throw new BadRequestError()
		}

		const playlistId = req.query.id
		const index = req.query.index
		const limit = req.query.limit

		const response = await dz.api.get_playlist_tracks(playlistId, { index, limit })
		return res.status(200).send(response)
	} catch (error: any) {
		if (isBadRequestError(error)) {
			logger.error(error.message)
			return res.status(400).send({ error: 'Bad request' })
		}
		// REPAIR: previously non-BadRequest errors fell through without ever
		// sending a response, hanging the Charts page request forever.
		logger.error(error)
		return res.status(500).send({ error: 'Could not load chart tracks' })
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
