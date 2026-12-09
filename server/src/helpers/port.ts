import { Port } from '../types'

/**
 * Normalize a port into a number, string, or false.
 *
 * @since	0.0.0
 */
export function normalizePort(portString: string): Port {
	const port = parseInt(portString, 10)

	if (isNaN(port)) {
		// named pipe
		return portString
	}

	if (port >= 0 && port <= 65535) {
		// 0 = ephemeral port
		// port number
		return port
	}

	// REPAIR: reject 0/out-of-range here instead of crashing listen() with
	// ERR_OUT_OF_RANGE later (named pipes still pass through above).
	return false
}
