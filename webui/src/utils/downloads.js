import { postToServer } from '@/utils/api'

/**
 * @param	{string}	url
 * @param	{number|null}	bitrate
 */
export function sendAddToQueue(url, bitrate = null) {
	if (!url) {
		console.error('No URL given to sendAddToQueue function!')
		return Promise.resolve(false)
	}

	// REPAIR: queue failures (not logged in, can't stream, server error)
	// used to vanish silently. The server also broadcasts queueError events
	// over the socket for most cases; this toast covers transport failures.
	return postToServer('addToQueue', { url, bitrate }).catch(error => {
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
