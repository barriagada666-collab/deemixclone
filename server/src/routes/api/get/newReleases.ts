// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { getAlbumDetails } from './albumSearch'

const path: ApiHandler['path'] = '/newReleases'

const handler: ApiHandler['handler'] = async (req, res) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]

	const results = await dz.gw.get_page('channels/explore')

	// REPAIR (#6): tolerate layout changes — missing sections yield an
	// empty (but well-formed) result instead of a crash.
	const allSections = Array.isArray(results?.sections) ? results.sections : []
	const music_section = allSections.find(
		(e: any) =>
			typeof e?.section_id === 'string' && e.section_id.includes('module_id=83718b7b-5503-4062-b8b9-3530e2e2cefa')
	)

	const channels = Array.isArray(music_section?.items)
		? music_section.items.map((e: any) => e?.target).filter(Boolean)
		: []

	const newReleasesByChannel = <any[][]>await Promise.all(channels.map((c: string) => channelNewReleases(dz, c)))

	const seen = new Set()
	const distinct: any[] = []

	newReleasesByChannel.forEach(l => {
		l.forEach(r => {
			if (!seen.has(r.ALB_ID)) {
				seen.add(r.ALB_ID)
				distinct.push(r)
			}
		})
	})

	distinct.sort((a, b) =>
		a.DIGITAL_RELEASE_DATE < b.DIGITAL_RELEASE_DATE ? 1 : b.DIGITAL_RELEASE_DATE < a.DIGITAL_RELEASE_DATE ? -1 : 0
	)

	const now = Date.now()
	const delta = 8 * 24 * 60 * 60 * 1000

	const recent = distinct.filter((x: any) => now - Date.parse(x.DIGITAL_RELEASE_DATE) < delta)

	const albums = (await Promise.all(recent.map((c: any) => getAlbumDetails(dz, c.ALB_ID).catch(() => null)))).filter(
		Boolean
	)

	const output = {
		data: albums,
		total: albums.length
	}

	return res.send(output)
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler

async function channelNewReleases(dz: any, channelName: string): Promise<any[]> {
	const channelData = await dz.gw.get_page(channelName)
	const re = /^New.*releases$/

	const sections = Array.isArray(channelData?.sections) ? channelData.sections : []
	const newReleases = sections.find((e: any) => re.test(e?.title ?? ''))

	if (!newReleases) {
		return []
	} else if ('target' in newReleases) {
		const showAll = await dz.gw.get_page(newReleases.target)
		const items = Array.isArray(showAll?.sections?.[0]?.items) ? showAll.sections[0].items : []
		return items.map((e: any) => e?.data).filter(Boolean)
	} else if ('items' in newReleases) {
		const items = Array.isArray(newReleases.items) ? newReleases.items : []
		return items.map((e: any) => e?.data).filter(Boolean)
	} else {
		return []
	}
}
