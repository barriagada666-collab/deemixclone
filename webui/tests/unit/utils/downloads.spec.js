import { aggregateDownloadLinks, buildDeezerLink, resolveDownloadLink } from '../../../src/utils/downloads'

describe('download utils', () => {
	describe('aggregateDownloadLinks', () => {
		it('merges links into a single string', () => {
			const release = { link: 'abcde' }
			const aggregated = aggregateDownloadLinks([release, release])

			expect(aggregated).toBe('abcde;abcde')
		})

		it('drops empty links instead of emitting separators', () => {
			expect(aggregateDownloadLinks([{ link: 'a' }, { link: undefined }, {}, { link: 'b' }])).toBe('a;b')
		})
	})

	describe('buildDeezerLink', () => {
		it('builds canonical URLs', () => {
			expect(buildDeezerLink('album', 123)).toBe('https://www.deezer.com/album/123')
			expect(buildDeezerLink('playlist', '456')).toBe('https://www.deezer.com/playlist/456')
		})

		it('returns null without type or id', () => {
			expect(buildDeezerLink('album', null)).toBeNull()
			expect(buildDeezerLink('album', '')).toBeNull()
			expect(buildDeezerLink('', 1)).toBeNull()
		})
	})

	describe('resolveDownloadLink', () => {
		it('prefers the API link', () => {
			expect(resolveDownloadLink({ id: 1, link: 'https://x/y' }, 'album')).toBe('https://x/y')
		})

		it('falls back to a canonical Deezer URL when link is missing', () => {
			expect(resolveDownloadLink({ id: 42 }, 'album')).toBe('https://www.deezer.com/album/42')
			expect(resolveDownloadLink({ id: 7 }, 'playlist')).toBe('https://www.deezer.com/playlist/7')
		})

		it('supports Spotify objects through their uri', () => {
			expect(resolveDownloadLink({ uri: 'spotify:playlist:abc' }, 'spotify')).toBe('spotify:playlist:abc')
		})

		it('returns null for empty objects', () => {
			expect(resolveDownloadLink(null, 'album')).toBeNull()
			expect(resolveDownloadLink({}, 'album')).toBeNull()
		})
	})
})
