// Emisor de eventos mínimo con la misma API ($on/$off/$emit) que antes
// proporcionaba `new Vue()`. Vue 3 ya no expone un bus de eventos propio.
const listeners = new Map()

export default {
	$on(event, callback) {
		if (!listeners.has(event)) listeners.set(event, new Set())
		listeners.get(event).add(callback)
	},
	$off(event, callback) {
		if (!callback) listeners.delete(event)
		else listeners.get(event)?.delete(callback)
	},
	$emit(event, ...args) {
		listeners.get(event)?.forEach(callback => callback(...args))
	}
}
