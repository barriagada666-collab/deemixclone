import fs from 'fs'
import path from 'path'
import request from 'supertest'
import { app } from '../../../tests/utils'

// The Spotify plugin (from the deemix package) drives spotify-web-api-node.
// Mock the SDK so the whole flow is exercised without real credentials or
// network: credential storage, token grant, playlist paging and error paths.
// eslint-disable-next-line @typescript-eslint/no-var-requires
const SpotifyWebApiMock = require('spotify-web-api-node')
jest.mock('spotify-web-api-node', () => {
	const api = {
		setAccessToken: jest.fn(),
		clientCredentialsGrant: jest.fn(),
		getPlaylist: jest.fn(),
		getPlaylistTracks: jest.fn(),
		getUserPlaylists: jest.fn(),
		getTrack: jest.fn(),
		getAlbum: jest.fn()
	}
	return jest.fn(() => api)
})

const api = SpotifyWebApiMock() as {
	setAccessToken: jest.Mock
	clientCredentialsGrant: jest.Mock
	getPlaylist: jest.Mock
	getPlaylistTracks: jest.Mock
	getUserPlaylists: jest.Mock
	getTrack: jest.Mock
	getAlbum: jest.Mock
}

const deemix = (app as any).get('deemix')

const realSetTimeout = global.setTimeout
const longTimerCallbacks: (() => void)[] = []

beforeAll(() => {
	// The plugin schedules a token refresh with setTimeout(expires_in * 1000).
	// Capture those (never run them) so a real one-hour timer cannot keep Jest
	// alive, while every other timer stays real.
	jest.spyOn(global, 'setTimeout').mockImplementation(((fn: any, ms?: number, ...args: any[]) => {
		if ((ms ?? 0) >= 60_000) {
			longTimerCallbacks.push(fn)
			return { unref: () => undefined } as any
		}
		return realSetTimeout(fn, ms, ...args)
	}) as any)
})

afterAll(() => {
	;(global.setTimeout as any).mockRestore()
})

beforeEach(() => {
	api.clientCredentialsGrant.mockResolvedValue({ body: { access_token: 'token-abc', expires_in: 3600 } })
})

const getSettingsData = async () => (await request(app).get('/api/getSettings')).body

const saveSpotify = async (spotifySettings: any) => {
	const settingsData = await getSettingsData()
	return request(app).post('/api/saveSettings').send({ settings: settingsData.settings, spotifySettings })
}

const spotifyStatus = async () => (await request(app).get('/api/spotifyStatus')).body.spotifyEnabled

describe('Spotify settings and credentials', () => {
	it('reports Spotify disabled before credentials are configured', async () => {
		expect(await spotifyStatus()).toBe(false)
	})

	it('enables Spotify after saving client credentials and keeps them owner-only on disk', async () => {
		const result = await saveSpotify({ clientId: 'test-id', clientSecret: 'test-secret', fallbackSearch: true })

		expect(result.status).toBe(200)
		expect(result.body).toEqual({ result: true })
		expect(api.clientCredentialsGrant).toHaveBeenCalled()
		expect(await spotifyStatus()).toBe(true)

		const configFile = path.join(deemix.plugins.spotify.configFolder, 'config.json')
		const stat = fs.statSync(configFile)
		expect(stat.mode & 0o777).toBe(0o600)
	})

	it('keeps stored credentials when a client saves settings without spotifySettings', async () => {
		const settingsData = await getSettingsData()
		const result = await request(app).post('/api/saveSettings').send({ settings: settingsData.settings })

		expect(result.body).toEqual({ result: true })
		expect(await spotifyStatus()).toBe(true)
		const saved = (await getSettingsData()).spotifySettings
		expect(saved.clientId).toBe('test-id')
		expect(saved.clientSecret).toBe('test-secret')
		expect(saved.fallbackSearch).toBe(true)
	})

	it('keeps the secret when a client that never saw it sends an empty one', async () => {
		await saveSpotify({ clientId: 'test-id', clientSecret: '' })

		expect(await spotifyStatus()).toBe(true)
		expect((await getSettingsData()).spotifySettings.clientSecret).toBe('test-secret')
	})

	it('still allows explicitly clearing the credentials', async () => {
		await saveSpotify({ clientId: '', clientSecret: '' })

		expect(await spotifyStatus()).toBe(false)
		// Restore them for the remaining tests.
		await saveSpotify({ clientId: 'test-id', clientSecret: 'test-secret' })
		expect(await spotifyStatus()).toBe(true)
	})
})

describe('Spotify tracklists', () => {
	it('pages a Spotify playlist and strips null items', async () => {
		api.getPlaylist.mockResolvedValue({
			body: {
				id: 'pl1',
				name: 'Test playlist',
				tracks: {
					items: [{ track: { id: 't1', name: 'A' } }, null, { track: { id: 't2', name: 'B' } }],
					next: 'https://api.spotify.com/v1/playlists/pl1/tracks?offset=2&limit=2'
				}
			}
		})
		api.getPlaylistTracks.mockResolvedValue({
			body: { items: [{ track: { id: 't3', name: 'C' } }], next: null }
		})

		const result = await request(app).get('/api/getTracklist?type=spotifyplaylist&id=pl1')

		expect(result.status).toBe(200)
		expect(result.body.name).toBe('Test playlist')
		expect(result.body.tracks.map((track: any) => track.id)).toEqual(['t1', 't2', 't3'])
		expect(result.body.tracks[0].selected).toBe(false)
		expect(api.getPlaylistTracks).toHaveBeenCalledWith('pl1', { offset: '2', limit: '2' })
	})

	it('answers a structured error instead of hanging when Spotify fails', async () => {
		api.getPlaylist.mockRejectedValue(new Error('Spotify is down'))

		const result = await request(app).get('/api/getTracklist?type=spotifyplaylist&id=pl1')

		expect(result.status).toBe(502)
		expect(result.body.error).toBe('spotifyRequestFailed')
		expect(result.body.tracks).toEqual([])
	})
})

describe('Spotify user playlists', () => {
	it('pages the playlists and skips malformed entries', async () => {
		const convert = jest
			.spyOn(deemix.plugins.spotify, '_convertPlaylistStructure')
			.mockImplementation((playlist: any) => ({ title: playlist.name }))
		api.getUserPlaylists
			.mockResolvedValueOnce({
				body: {
					items: [{ name: 'one' }, null, { name: 'two' }],
					next: 'https://api.spotify.com/v1/users/someone/playlists?offset=2&limit=2'
				}
			})
			.mockResolvedValueOnce({ body: { items: [{ name: 'three' }], next: null } })

		const result = await request(app).get('/api/getUserSpotifyPlaylists?spotifyUser=someone')

		expect(result.body.map((playlist: any) => playlist.title)).toEqual(['one', 'two', 'three'])
		convert.mockRestore()
	})

	it('requires a username', async () => {
		const result = await request(app).get('/api/getUserSpotifyPlaylists')
		expect(result.body.error).toBe('wrongSpotifyUsername')
	})

	it('answers a structured error when Spotify fails', async () => {
		api.getUserPlaylists.mockRejectedValue(new Error('nope'))

		const result = await request(app).get('/api/getUserSpotifyPlaylists?spotifyUser=someone')

		expect(result.body.error).toBe('spotifyRequestFailed')
	})
})
