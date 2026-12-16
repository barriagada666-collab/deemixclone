import { pageAll, parseSpotifyUrl, resolveSpotifyTracks, toTrackMeta } from './spotify'

describe('parseSpotifyUrl', () => {
	it.each([
		['spotify:track:abc123', { type: 'track', id: 'abc123' }],
		['spotify:album:abc123', { type: 'album', id: 'abc123' }],
		['spotify:playlist:abc123', { type: 'playlist', id: 'abc123' }],
		['https://open.spotify.com/track/abc123', { type: 'track', id: 'abc123' }],
		['https://open.spotify.com/intl-es/album/abc123?si=xyz', { type: 'album', id: 'abc123' }],
		['https://open.spotify.com/playlist/abc123/', { type: 'playlist', id: 'abc123' }]
	])('parses %s', (url, expected) => {
		expect(parseSpotifyUrl(url as string)).toEqual(expected)
	})

	it.each(['', 'https://example.com/track/abc', 'spotify:artist:abc', 'not a url'])('rejects %p', url => {
		expect(parseSpotifyUrl(url as string)).toBeNull()
	})
})

describe('pageAll', () => {
	it('follows next pages and concatenates their items', async () => {
		const fetchPage = jest.fn(async ({ offset }: { offset: string }) => ({
			body: { items: [`item-${offset}`], next: null }
		}))
		const items = await pageAll({ items: ['item-0'], next: 'https://api.spotify.com/v1/x?offset=1&limit=1' }, fetchPage)

		expect(items).toEqual(['item-0', 'item-1'])
		expect(fetchPage).toHaveBeenCalledWith({ offset: '1', limit: '1' })
	})

	it('stops on a non-advancing offset instead of looping forever', async () => {
		const fetchPage = jest.fn(async () => ({
			body: { items: ['again'], next: 'https://api.spotify.com/v1/x?offset=1&limit=1' }
		}))
		const items = await pageAll({ items: ['first'], next: 'https://api.spotify.com/v1/x?offset=1&limit=1' }, fetchPage)

		expect(items).toEqual(['first', 'again'])
		expect(fetchPage).toHaveBeenCalledTimes(1)
	})
})

describe('toTrackMeta', () => {
	it('normalizes a Spotify track', () => {
		expect(
			toTrackMeta({
				id: 't1',
				uri: 'spotify:track:t1',
				name: 'Song',
				artists: [{ name: 'A' }, { name: 'B' }],
				album: { name: 'Album', images: [{ url: 'cover' }] },
				duration_ms: 1234
			})
		).toEqual({
			id: 't1',
			uri: 'spotify:track:t1',
			name: 'Song',
			artists: ['A', 'B'],
			album: 'Album',
			durationMs: 1234,
			cover: 'cover'
		})
	})

	it.each([null, {}, { id: 'x', type: 'episode' }])('skips %p', value => {
		expect(toTrackMeta(value)).toBeNull()
	})
})

describe('resolveSpotifyTracks', () => {
	const makeSp = () => ({
		getTrack: jest.fn(),
		getAlbum: jest.fn(),
		getAlbumTracks: jest.fn(),
		getPlaylist: jest.fn(),
		getPlaylistTracks: jest.fn()
	})

	it('resolves a single track', async () => {
		const sp = makeSp()
		sp.getTrack.mockResolvedValue({ body: { id: 't1', name: 'Song', artists: [{ name: 'A' }] } })

		const result = await resolveSpotifyTracks(sp, { type: 'track', id: 't1' })

		expect(result.title).toBe('Song')
		expect(result.tracks.map(track => track.id)).toEqual(['t1'])
	})

	it('pages album tracks', async () => {
		const sp = makeSp()
		sp.getAlbum.mockResolvedValue({
			body: {
				name: 'Album',
				tracks: {
					items: [{ id: 't1', name: 'One' }],
					next: 'https://api.spotify.com/v1/albums/a/tracks?offset=1&limit=1'
				}
			}
		})
		sp.getAlbumTracks.mockResolvedValue({ body: { items: [{ id: 't2', name: 'Two' }], next: null } })

		const result = await resolveSpotifyTracks(sp, { type: 'album', id: 'a' })

		expect(result.title).toBe('Album')
		expect(result.tracks.map(track => track.id)).toEqual(['t1', 't2'])
	})

	it('filters a playlist by selected track URIs', async () => {
		const sp = makeSp()
		sp.getPlaylist.mockResolvedValue({
			body: {
				name: 'Mix',
				tracks: {
					items: [{ track: { id: 't1', name: 'One' } }, { track: { id: 't2', name: 'Two' } }, null],
					next: null
				}
			}
		})

		const result = await resolveSpotifyTracks(sp, { type: 'playlist', id: 'p' }, ['spotify:track:t2'])

		expect(result.link).toBe('https://open.spotify.com/playlist/p')
		expect(result.tracks.map(track => track.id)).toEqual(['t2'])
	})
})
