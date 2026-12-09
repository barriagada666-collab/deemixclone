// REPAIR (navigation race): the router guard fetches tracklist data and
// emits it on EventBus *before* the Tracklist component mounts and
// registers its listeners, so fast responses were lost and the page stayed
// on "Loading...". The router now also stores the payload here keyed by
// `${type}:${id}`; Tracklist consumes it on mount (and falls back to its
// own fetch when the cache misses).
const cache = new Map()

export function setTracklistCache(type, id, data) {
	if (!type || id === undefined || id === null) return
	cache.set(`${type}:${id}`, data)
}

export function getTracklistCache(type, id) {
	if (!type || id === undefined || id === null) return undefined
	return cache.get(`${type}:${id}`)
}
