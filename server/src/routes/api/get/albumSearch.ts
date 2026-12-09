import type { RequestHandler } from 'express'
// @ts-expect-error
import { Deezer } from 'deezer-js'

import type { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'

export interface RawAlbumQuery {
	term: string
	start?: string
	nb?: string
}

export interface AlbumSearchParams extends Omit<RawAlbumQuery, 'start' | 'nb'> {
	start: number
	nb: number
}

export interface AlbumResponse {
	data: any[]
	total: number
}

const path: ApiHandler['path'] = '/album-search/'

const handler: RequestHandler<{}, {}, {}, RawAlbumQuery> = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]

	if (!req.query) {
		return res.status(400).send()
	}

	const { term, start, nb } = parseQuery(req.query)

	if (!term || term.trim() === '') {
		return res.status(400).send()
	}

	const results = await dz.gw.search_music(term, 'ALBUM', { index: start, limit: nb })

	// REPAIR (#6/#11): tolerate error payloads without `data`; clamp fan-out.
	const resultList = Array.isArray(results?.data) ? results.data : []
	const albums = await Promise.all(
		resultList.slice(0, 30).map((c: any) => getAlbumDetails(dz, c.ALB_ID).catch(() => null))
	)
	const cleanAlbums = albums.filter(Boolean)

	const output: AlbumResponse = {
		data: cleanAlbums,
		total: cleanAlbums.length
	}

	return res.send(output)
}

const apiHandler = { path, handler }

function parseQuery(query: RawAlbumQuery): AlbumSearchParams {
	// REPAIR (#11): NaN/out-of-range pagination is clamped, never passed on.
	const parsedStart = parseInt(String(query.start), 10)
	const startingPoint = Number.isFinite(parsedStart) && parsedStart >= 0 ? parsedStart : 0

	const parsedNb = parseInt(String(query.nb), 10)
	const newNb = Number.isFinite(parsedNb) && parsedNb >= 1 ? Math.min(parsedNb, 100) : 30

	return {
		term: query.term,
		start: startingPoint,
		nb: newNb
	}
}

async function getAlbumDetails(dz: any, albumId: string): Promise<any> {
	const result = await dz.gw.get_album_page(albumId)
	const output = result?.DATA
	if (!output || typeof output !== 'object') throw new Error(`Album page unavailable: ${albumId}`)

	let duration = 0
	const songs = Array.isArray(result?.SONGS?.data) ? result.SONGS.data : []
	songs.forEach((s: any) => {
		if (s && 'DURATION' in s) {
			const seconds = parseInt(s.DURATION, 10)
			if (Number.isFinite(seconds)) duration += seconds
		}
	})

	output.DURATION = duration
	output.NUMBER_TRACK = result?.SONGS?.total ?? songs.length
	output.LINK = `https://deezer.com/album/${output.ALB_ID ?? albumId}`

	return output
}

export { apiHandler, getAlbumDetails }
