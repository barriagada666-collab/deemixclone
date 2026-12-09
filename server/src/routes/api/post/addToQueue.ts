// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { logger } from '../../../helpers/logger'

const path: ApiHandler['path'] = '/addToQueue'

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const deemix = req.app.get('deemix')
	const dz = sessionDZ[req.session.id]

	// REPAIR (#3/#11): validate the body before dereferencing it, allowlist
	// bitrates, and bound the number of URLs per request.
	const rawUrl = req.body?.url
	if (typeof rawUrl !== 'string' || !rawUrl.trim()) {
		return res.status(400).send({ result: false, error: 'Missing url' })
	}

	const url = rawUrl
		.split(/[\s;]+/)
		.filter(Boolean)
		.slice(0, 100)
	if (url.length === 0) {
		return res.status(400).send({ result: false, error: 'Missing url' })
	}

	const ALLOWED_BITRATES = [0, 1, 3, 9, 13, 14, 15]
	let bitrate = req.body.bitrate
	if (bitrate === 'null' || bitrate === null || bitrate === undefined) {
		bitrate = Number(deemix.getSettings().settings.maxBitrate)
	}
	bitrate = Number(bitrate)
	if (!ALLOWED_BITRATES.includes(bitrate)) {
		return res.status(400).send({ result: false, error: 'Invalid bitrate' })
	}
	let obj: any

	try {
		obj = await deemix.addToQueue(dz, url, bitrate)
	} catch (e: any) {
		res.send({ result: false, errid: e.name, data: { url, bitrate } })
		switch (e.name) {
			case 'NotLoggedIn':
				deemix.listener.send('queueError' + e.name)
				break
			case 'CantStream':
				deemix.listener.send('queueError' + e.name, e.bitrate)
				break
			default:
				logger.error(e)
				break
		}
		return
	}

	res.send({ result: true, data: { url, bitrate, obj } })
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
