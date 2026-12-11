import { postToServer } from '@/utils/api'

/**
 * Builds a canonical Deezer link for an entity type and id.
 * @param	{'track'|'album'|'playlist'|'artist'}	type
 * @param	{string|number}	id
 * @returns	{string|null}
 */
export function buildDeezerLink(type, id) {
	if (!type || id === undefined || id === null || id === '') return null
	return `https://www.deezer.com/${type}/${id}`
}

/**
 * Resolves the best download link for a release-like object.
 * Falls back to the Deezer URL built from its id when the API payload
 * omits `link` (common for gw/favorites responses), and supports the
 * Spotify objects, which expose `uri` instead.
 * @param	{object}	release
 * @param	{'track'|'album'|'playlist'|'artist'|'spotify'}	type
 * @returns	{string|null}
 */
export function resolveDownloadLink(release, type) {
	if (!release) return null
	if (typeof release === 'string') return release
	if (type === 'spotify') return release.uri || release.external_urls?.spotify || release.link || null
	if (release.link) return release.link
	const id = release.id ?? release.SNG_ID ?? release.ALB_ID ?? release.PLAYLIST_ID ?? release.ART_ID
	return buildDeezerLink(type, id)
}

/**
 * @param	{string}	url
 * @param	{number|null}	bitrate
 */
export function sendAddToQueue(url, bitrate = null) {
	// REPAIR: an undefined/empty link used to fail silently (nothing was
	// queued and no feedback was shown). Validate and report it.
	const link = typeof url === 'string' ? url.trim() : ''
	if (!link) {
		console.error('No URL given to sendAddToQueue function!', { url })
		window.dispatchEvent(
			new CustomEvent('deemix:toast', { detail: { msg: 'No download link found for this item', icon: 'error' } })
		)
		return Promise.resolve(false)
	}

	// REPAIR: queue failures (not logged in, can't stream, server error)
	// used to vanish silently. The server also broadcasts queueError events
	// over the socket for most cases; this toast covers transport failures.
	return postToServer('addToQueue', { url: link, bitrate }).catch(error => {
		console.error('Failed to add to queue:', error)
		window.dispatchEvent(
			new CustomEvent('deemix:toast', { detail: { msg: 'Could not add to download queue', icon: 'error' } })
		)
		return false
	})
}

/**
 * @param {{ link: string }[]} releases
 * @returns {string}
 */
export function aggregateDownloadLinks(releases) {
	const links = (releases || []).map(release => release.link).filter(Boolean)

	return links.join(';')
}
