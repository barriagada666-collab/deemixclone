export type SpotifyLinkType = 'track' | 'album' | 'playlist'

export interface ParsedSpotifyLink {
	type: SpotifyLinkType
	id: string
}

export interface SpotdlTrackMeta {
	id: string
	uri: string
	name: string
	artists: string[]
	album: string
	durationMs: number
	cover: string | null
}

export interface ResolvedSpotifyCollection {
	title: string
	link: string
	tracks: SpotdlTrackMeta[]
}

const SPOTIFY_TYPES: SpotifyLinkType[] = ['track', 'album', 'playlist']
const MAX_PAGES = 50

/** Accepts `spotify:type:id` URIs and open.spotify.com URLs (incl. /intl-xx/). */
export const parseSpotifyUrl = (url: string): ParsedSpotifyLink | null => {
	if (typeof url !== 'string') return null
	const trimmed = url.trim()
	const uriMatch = /^spotify:(track|album|playlist):([A-Za-z0-9]+)$/.exec(trimmed)
	if (uriMatch) return { type: uriMatch[1] as SpotifyLinkType, id: uriMatch[2] }

	let parsed: URL
	try {
		parsed = new URL(trimmed)
	} catch {
		return null
	}
	if (!/(^|\.)spotify\.com$/.test(parsed.hostname)) return null
	const parts = parsed.pathname.split('/').filter(Boolean)
	const index = parts.findIndex(part => (SPOTIFY_TYPES as string[]).includes(part))
	if (index === -1 || !parts[index + 1]) return null
	return { type: parts[index] as SpotifyLinkType, id: parts[index + 1] }
}

const extractTrackId = (value: string): string | null => {
	const match = /(?:spotify:track:|[/:]track[/:])([A-Za-z0-9]+)/.exec(value)
	return match ? match[1] : null
}

const readNextParams = (next: string): URLSearchParams | null => {
	try {
		return new URL(next).searchParams
	} catch {
		return null
	}
}

/**
 * Walks a Spotify paging object (tracks, user playlists...) following `next`.
 * Guarded against repeated/non-advancing offsets and runaway pagination, which
 * used to loop forever on a malformed `next` URL.
 */
export const pageAll = async (
	firstPage: any,
	fetchPage: (params: { offset: string; limit: string }) => Promise<any>,
	maxPages = MAX_PAGES
): Promise<any[]> => {
	let page = firstPage
	let items: any[] = Array.isArray(page?.items) ? page.items : []
	let pages = 0
	let lastOffset = -1
	while (page?.next && pages < maxPages) {
		const params = readNextParams(page.next)
		if (!params) break
		const offset = params.get('offset')
		const limit = params.get('limit')
		if (!offset || !limit || Number(offset) <= lastOffset) break
		lastOffset = Number(offset)
		pages++
		page = (await fetchPage({ offset, limit }))?.body
		const nextItems = Array.isArray(page?.items) ? page.items : []
		items = items.concat(nextItems)
	}
	return items
}

/** Normalizes a Spotify track object into the few fields the engine needs. */
export const toTrackMeta = (track: any): SpotdlTrackMeta | null => {
	if (!track || typeof track !== 'object' || !track.id) return null
	if (track.type && track.type !== 'track') return null // skip podcast episodes
	return {
		id: String(track.id),
		uri: track.uri ?? `spotify:track:${track.id}`,
		name: track.name ?? 'Unknown title',
		artists: Array.isArray(track.artists) ? track.artists.map((artist: any) => artist?.name).filter(Boolean) : [],
		album: track.album?.name ?? '',
		durationMs: typeof track.duration_ms === 'number' ? track.duration_ms : 0,
		cover: track.album?.images?.[0]?.url ?? null
	}
}

/**
 * Resolves a Spotify link into downloadable track metadata using the
 * client-credentials SDK instance from the existing Spotify plugin.
 */
export const resolveSpotifyTracks = async (
	sp: any,
	parsed: ParsedSpotifyLink,
	selected?: string[]
): Promise<ResolvedSpotifyCollection> => {
	if (parsed.type === 'track') {
		const track = (await sp.getTrack(parsed.id)).body
		const meta = toTrackMeta(track)
		return {
			title: meta?.name ?? parsed.id,
			link: `https://open.spotify.com/track/${parsed.id}`,
			tracks: meta ? [meta] : []
		}
	}

	if (parsed.type === 'album') {
		const album = (await sp.getAlbum(parsed.id)).body
		const items = await pageAll(album?.tracks, params => sp.getAlbumTracks(parsed.id, params))
		const tracks = items.map(toTrackMeta).filter(Boolean) as SpotdlTrackMeta[]
		return {
			title: album?.name ?? parsed.id,
			link: `https://open.spotify.com/album/${parsed.id}`,
			tracks
		}
	}

	const playlist = (await sp.getPlaylist(parsed.id)).body
	const items = await pageAll(playlist?.tracks, params => sp.getPlaylistTracks(parsed.id, params))
	const tracks = items.map((item: any) => toTrackMeta(item?.track)).filter(Boolean) as SpotdlTrackMeta[]
	const wanted = new Set((selected ?? []).map(extractTrackId).filter(Boolean))
	const filteredTracks = wanted.size ? tracks.filter(track => wanted.has(track.id)) : tracks
	return {
		title: playlist?.name ?? parsed.id,
		link: `https://open.spotify.com/playlist/${parsed.id}`,
		tracks: filteredTracks
	}
}
