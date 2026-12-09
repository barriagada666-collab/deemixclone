function appendParams(url, data) {
	Object.keys(data || {}).forEach(key => {
		const value = data[key]
		// REPAIR: undefined/null params used to be serialized as the literal
		// strings "undefined"/"null" (e.g. search start/nb).
		if (value === undefined || value === null) return
		url.searchParams.append(key, value)
	})
}

async function parseJsonOrThrow(response) {
	const text = await response.text()
	try {
		return text ? JSON.parse(text) : {}
	} catch {
		// Non-JSON (e.g. an HTML 500 page): surface a real Error.
		throw new Error(`Server returned HTTP ${response.status} (non-JSON response)`)
	}
}

export async function fetchData(key, data = {}, method = 'GET') {
	const url = new URL(`${window.location.origin}${location.base}api/${key}`)
	appendParams(url, data)

	try {
		const response = await fetch(url.href, { method })
		const parsed = await parseJsonOrThrow(response)
		// API error payloads (analyzeLink, search, favorites...) are JSON with
		// error fields even on 4xx/5xx: callers inspect them, so return them.
		// Only throw when an error status carries no structured error.
		if (!response.ok && !('error' in parsed) && !('errorCode' in parsed) && !('errorMessage' in parsed)) {
			throw new Error(`Request to ${key} failed with HTTP ${response.status}`)
		}
		return parsed
	} catch (error) {
		console.error('There has been a problem with your fetch operation:', error)
		throw error
	}
}

export function sendToServer(key, data) {
	const url = new URL(`${window.location.origin}${location.base}api/${key}`)
	appendParams(url, data)

	fetch(url.href).catch(error => {
		console.error('There has been a problem with your fetch operation:', error)
	})
}

export async function postToServer(endpoint, data) {
	const url = new URL(`${window.location.origin}${location.base}api/${endpoint}`)

	try {
		const response = await fetch(url, {
			body: JSON.stringify(data),
			headers: {
				'Content-Type': 'application/json'
			},
			method: 'POST'
		})
		const parsed = await parseJsonOrThrow(response)
		// REPAIR: previously every failure was swallowed and callers received
		// `undefined`, then crashed destructuring it (Settings login, app
		// autologin...). Now failures reject with a descriptive Error and
		// structured server errors (with .error) reject carrying the payload.
		if (!response.ok) {
			const error = new Error(parsed.error || `Request to ${endpoint} failed with HTTP ${response.status}`)
			error.payload = parsed
			error.status = response.status
			throw error
		}
		return parsed
	} catch (error) {
		console.error('There has been a problem with your fetch operation:', error)
		throw error
	}
}
