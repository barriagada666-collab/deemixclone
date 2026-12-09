// https://stackoverflow.com/questions/7451508/html5-audio-playback-with-fade-in-and-fade-out#answer-13149848

// REPAIR: track the in-flight fade per element. Starting a new fade cancels
// the previous one (and resolves its promise) instead of two intervals
// fighting over element.volume (a fade-in could keep raising volume after
// the user paused or switched tracks).
const activeFades = new WeakMap()

export function adjustVolume(element, newVolume, { duration = 1000, easing = swing, interval = 13 } = {}) {
	const previous = activeFades.get(element)
	if (previous) {
		clearInterval(previous.timer)
		activeFades.delete(element)
		previous.resolve()
	}

	const target = Math.min(1, Math.max(0, newVolume))
	const originalVolume = element.volume
	const delta = target - originalVolume

	if (!delta || !duration || !easing || !interval) {
		element.volume = target
		return Promise.resolve()
	}

	const ticks = Math.max(1, Math.floor(duration / interval))
	let tick = 1

	return new Promise(resolve => {
		const timer = setInterval(() => {
			element.volume = originalVolume + easing(tick / ticks) * delta
			if (++tick >= ticks) {
				clearInterval(timer)
				activeFades.delete(element)
				resolve()
			}
		}, interval)
		activeFades.set(element, { timer, resolve })
	})
}

export function swing(p) {
	return 0.5 - Math.cos(p * Math.PI) / 2
}
