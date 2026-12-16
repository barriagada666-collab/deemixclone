import { Server as WsServer } from 'ws'
import { logger } from '../../helpers/logger'
import { DeemixApp } from '../../app'
import { Settings, SpotifySettings } from '../../types'

const eventName = 'saveSettings'

export interface SaveSettingsData {
	settings: Settings
	spotifySettings: SpotifySettings
}

const isPlainObject = (v: any) => typeof v === 'object' && v !== null && !Array.isArray(v)

const cb = (data: SaveSettingsData, _: any, __: WsServer, deemix: DeemixApp) => {
	// REPAIR: guard malformed payloads instead of crashing the ws handler
	// (deemix.saveSettings dereferences the settings object).
	if (!data || !isPlainObject(data.settings)) {
		logger.error('saveSettings ignored: missing/invalid settings payload')
		return
	}
	try {
		deemix.saveSettings(data.settings, isPlainObject(data.spotifySettings) ? data.spotifySettings : {})
		logger.info('Settings saved')
		// Broadcast the stored credentials (not the raw payload): an empty
		// payload must not blank the settings page, and the client secret is
		// filtered per client by the listener.
		const spotifySettings = deemix.plugins.spotify.getSettings()
		deemix.listener.send('updateSettings', { settings: data.settings, spotifySettings })
	} catch (e: any) {
		logger.error(e)
	}
}

export default { eventName, cb }
