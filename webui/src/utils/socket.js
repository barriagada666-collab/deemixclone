// REPAIR: the previous implementation extended WebSocket, which made
// reconnection impossible (a closed WebSocket can never reopen). After a
// server restart every queue/settings event was silently lost and the UI
// kept claiming to be connected. This wrapper owns the underlying socket,
// queues emits while disconnected, and reconnects with backoff while
// re-registering all listeners.
class CustomSocket {
	constructor(url) {
		this._url = url
		this._ws = null
		this._listeners = new Map() // key -> Map<callback, handler>
		this._externalListeners = new Map() // event type -> Set<fn>
		this._pendingQueue = []
		this._reconnectTimer = null
		this._reconnectDelay = 1000
		this._closedByUser = false
		this._connect()
	}

	get readyState() {
		return this._ws ? this._ws.readyState : WebSocket.CLOSED
	}

	_connect() {
		const ws = new WebSocket(this._url)
		this._ws = ws

		ws.addEventListener('open', () => {
			this._reconnectDelay = 1000
			const pending = this._pendingQueue.splice(0)
			pending.forEach(payload => {
				try {
					ws.send(payload)
				} catch {}
			})
		})

		ws.addEventListener('message', event => {
			let messageData
			try {
				messageData = JSON.parse(event.data)
			} catch {
				return
			}
			const callbacks = this._listeners.get(messageData.key)
			if (!callbacks) return
			callbacks.forEach(cb => {
				try {
					cb(messageData.data)
				} catch (error) {
					console.warn(`Socket listener for "${messageData.key}" threw:`, error)
				}
			})
		})

		ws.addEventListener('close', () => {
			if (this._closedByUser) return
			this._scheduleReconnect()
		})

		// Re-attach external (addEventListener) listeners to the new instance.
		this._externalListeners.forEach((fns, type) => {
			fns.forEach(fn => ws.addEventListener(type, fn))
		})
	}

	_scheduleReconnect() {
		if (this._reconnectTimer || this._closedByUser) return
		this._reconnectTimer = setTimeout(() => {
			this._reconnectTimer = null
			this._connect()
		}, this._reconnectDelay)
		this._reconnectDelay = Math.min(this._reconnectDelay * 2, 10000)
	}

	addEventListener(type, fn) {
		if (!this._externalListeners.has(type)) this._externalListeners.set(type, new Set())
		this._externalListeners.get(type).add(fn)
		if (this._ws) this._ws.addEventListener(type, fn)
	}

	removeEventListener(type, fn) {
		this._externalListeners.get(type)?.delete(fn)
		if (this._ws) this._ws.removeEventListener(type, fn)
	}

	emit(key, data) {
		const payload = JSON.stringify({ key, data })
		if (this._ws && this._ws.readyState === WebSocket.OPEN) {
			try {
				this._ws.send(payload)
				return true
			} catch {
				// fall through to queueing
			}
		}
		if (this._pendingQueue.length >= 100) {
			console.warn(`Socket queue full; dropping "${key}" message`)
			return false
		}
		this._pendingQueue.push(payload)
		this._scheduleReconnect()
		return true
	}

	on(key, cb) {
		if (!this._listeners.has(key)) this._listeners.set(key, new Set())
		this._listeners.get(key).add(cb)
	}

	off(key, cb) {
		if (!this._listeners.has(key)) return
		if (cb) {
			this._listeners.get(key).delete(cb)
		} else {
			this._listeners.delete(key)
		}
	}

	close() {
		this._closedByUser = true
		if (this._reconnectTimer) clearTimeout(this._reconnectTimer)
		this._ws?.close()
	}
}

export const socket = new CustomSocket((location.protocol === 'https:' ? 'wss://' : 'ws://') + location.host + location.base)
