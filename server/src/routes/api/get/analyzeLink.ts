import type { RequestHandler } from 'express'
// @ts-expect-error
import deemix from 'deemix'
// @ts-expect-error
import { Deezer } from 'deezer-js'

import type { ApiHandler, GetTrackResponse, GetAlbumResponse } from '../../../types'
import { sessionDZ } from '../../../app'

export interface AnalyzeQuery {
	term?: string
}

type ResBody = GetAlbumResponse | GetTrackResponse

const path: ApiHandler['path'] = '/analyzeLink'

const handler: RequestHandler<ResBody, {}, {}, AnalyzeQuery> = async (req, res) => {
	try {
		if (!req.query || !req.query.term) {
			return res.status(400).send({ errorMessage: 'No term specified', errorCode: 'AL01' })
		}

		const { term: linkToAnalyze } = req.query

		// REPAIR (#11): only pass allowlisted music hosts (or spotify: URIs)
		// to deemix.parseLink — it fetches deezer.page.link URLs itself,
		// which would otherwise be an SSRF vector for non-loopback hosts.
		if (!isSupportedLinkText(linkToAnalyze)) {
			return res
				.status(400)
				.send({ errorMessage: 'Not supported', errorCode: 'AL02' })
		}

		const [, linkType, linkId] = await deemix.parseLink(linkToAnalyze)
		const isTrackOrAlbum = ['track', 'album'].includes(linkType)

		if (isTrackOrAlbum) {
			if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
			const dz = sessionDZ[req.session.id]
			const apiMethod = linkType === 'track' ? 'get_track' : 'get_album'
			const resBody: ResBody = await dz.api[apiMethod](linkId)

			return res.status(200).send(resBody)
		}

		return res.status(400).send({ errorMessage: 'Not supported', errorCode: 'AL02' })
	} catch (error) {
		return res
			.status(500)
			.send({ errorMessage: 'The server had a problem. Please try again', errorCode: 'AL03' })
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler


const SUPPORTED_HOSTS = ['deezer.com', 'deezer.page.link', 'open.spotify.com', 'link.tospotify.com']

function isSupportedLinkText(text: unknown): boolean {
	if (typeof text !== 'string') return false
	const trimmed = text.trim()
	if (trimmed.toLowerCase().startsWith('spotify:')) return true
	try {
		const url = new URL(trimmed)
		if (url.protocol !== 'http:' && url.protocol !== 'https:') return false
		const host = url.hostname.toLowerCase()
		return SUPPORTED_HOSTS.some(domain => host === domain || host.endsWith('.' + domain))
	} catch {
		return false
	}
}
