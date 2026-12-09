import yargs from 'yargs'
import { hideBin } from 'yargs/helpers'
import type { Arguments } from './types'

import { DeemixServer } from './server'

// Direct-execution detection:
// - `process.mainModule` is deprecated/unreliable under webpack/Electron.
// - `require.main === module` is WRONG inside a webpack bundle: webpack makes
//   it true for the bundle entry, so Electron (which requires the bundle and
//   starts its own server) got a second server fighting for the same port.
// - argv[1] is the bundle path (`.../dist/app.js`, incl. pkg snapshots) only
//   when run directly with node; Electron sets it to the app path/executable.
const isDirectRun = !!process.argv[1] && process.argv[1].replace(/\\/g, '/').endsWith('/app.js')

if (isDirectRun) {
	const argv = yargs(hideBin(process.argv)).options({
		port: { type: 'string', default: '6595' },
		host: { type: 'string', default: '127.0.0.1' },
		locationbase: { type: 'string', default: '/' },
		singleuser: { type: 'boolean', default: false }
	}).argv as Arguments

	const DEEMIX_SERVER_PORT = process.env.DEEMIX_SERVER_PORT ?? argv.port
	const DEEMIX_HOST = process.env.DEEMIX_HOST ?? argv.host
	const DEEMIX_LOCATION_BASE = process.env.DEEMIX_LOCATION_BASE ?? argv.locationbase
	// BUGFIX: `!!env ?? argv` never reached argv (a boolean is never nullish),
	// so --singleuser was silently ignored unless the env var was set.
	const envSingleUser = process.env.DEEMIX_SINGLE_USER
	const IS_SINGLE_USER =
		envSingleUser !== undefined ? ['1', 'true', 'yes'].includes(envSingleUser.toLowerCase()) : !!argv.singleuser

	const server = new DeemixServer(DEEMIX_HOST, DEEMIX_SERVER_PORT, DEEMIX_LOCATION_BASE, IS_SINGLE_USER)
	server.init()

	const shutdown = async () => {
		await server.close()
		process.exit(0)
	}
	process.on('SIGINT', shutdown)
	process.on('SIGTERM', shutdown)
}

export { DeemixServer }
