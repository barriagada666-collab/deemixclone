import { ApiHandler, Settings, SpotifySettings } from '../../../types'

const path = '/saveSettings'

export interface SaveSettingsData {
	settings: Settings
	spotifySettings: SpotifySettings
}

const isPlainObject = (v: any) => typeof v === 'object' && v !== null && !Array.isArray(v)

const handler: ApiHandler['handler'] = (req, res) => {
	const deemix = req.app.get('deemix')
	// REPAIR: settings arrive as a JSON body (postToServer). The old handler
	// read req.query, so settings/spotifySettings were the string
	// "[object Object]" and saving over HTTP silently corrupted settings.
	// Accept the body shape, falling back to query for legacy callers.
	const body: SaveSettingsData = (req.body ?? {}) as SaveSettingsData
	const { settings, spotifySettings } = { ...req.query, ...body } as SaveSettingsData

	if (!isPlainObject(settings)) {
		return res.status(400).send({ result: false, error: 'Missing settings object' })
	}

	deemix.saveSettings(settings, isPlainObject(spotifySettings) ? spotifySettings : {})
	const storedSpotifySettings = deemix.plugins.spotify.getSettings()
	deemix.listener.send('updateSettings', { settings, spotifySettings: storedSpotifySettings })
	return res.send({ result: true })
}

const apiHandler = { path, handler }

export default apiHandler
