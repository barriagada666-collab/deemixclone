class CustomSocket extends WebSocket {
	constructor(args) {
		super(args)
		// key -> Map<callback, wrappedHandler>
		this.listeners = new Map()
		// REPAIR: messages emitted before the socket finished opening used to
		// be silently dropped (e.g. Settings "save" right after launch).
		this.pendingQueue = []

		this.addEventListener('open', () => {
			const pending = this.pendingQueue.splice(0)
			pending.forEach(payload => this.send(payload))
		})
	}

	emit(key, data) {
		const payload = JSON.stringify({ key, data })
		if (this.readyState === WebSocket.OPEN) {
			this.send(payload)
			return true
		}
		if (this.readyState === WebSocket.CONNECTING) {
			this.pendingQueue.push(payload)
			return true
		}
		console.warn(`Socket not open; dropping "${key}" message`)
		return false
	}

	on(key, cb) {
		if (!this.listeners.has(key)) this.listeners.set(key, new Map())
		const callbacks = this.listeners.get(key)
		// REPAIR: previously a second subscriber for the same key was silently
		// ignored, and off() removed the wrong function reference (a no-op).
		if (callbacks.has(cb)) return

		const handler = event => {
			let messageData
			try {
				messageData = JSON.parse(event.data)
			} catch {
				return
			}
			if (messageData.key === key) cb(messageData.data)
		}
		callbacks.set(cb, handler)
		this.addEventListener('message', handler)
	}

	off(key, cb) {
		if (!this.listeners.has(key)) return
		const callbacks = this.listeners.get(key)

		if (cb) {
			const handler = callbacks.get(cb)
			if (handler) this.removeEventListener('message', handler)
			callbacks.delete(cb)
		} else {
			callbacks.forEach(handler => this.removeEventListener('message', handler))
			callbacks.clear()
		}
		if (callbacks.size === 0) this.listeners.delete(key)
	}
}

export const socket = new CustomSocket((location.protocol === 'https:' ? 'wss://' : 'ws://') + location.host + location.base)
