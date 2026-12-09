import { isValidURL, convertDuration, convertDurationSeparated } from '../../../src/utils/utils'

describe('utils utils (needs refactor)', () => {
	describe('isValidURL', () => {
		it('returns a positive result with all supported URLs', () => {
			expect(isValidURL('https://www.deezer.com')).toBe(true)
			expect(isValidURL('https://deezer.page.link')).toBe(true)
			expect(isValidURL('https://open.spotify.com')).toBe(true)
			expect(isValidURL('https://link.tospotify.com')).toBe(true)
			expect(isValidURL('spotify:something')).toBe(true)
		})

		it('returns a negative result with a not supported URL', () => {
			expect(isValidURL('https://www.google.com')).toBe(false)
		})

		it('accepts deezer subdomains and full deezer links', () => {
			expect(isValidURL('https://www.deezer.com/en/track/123')).toBe(true)
			expect(isValidURL('https://deezer.com/album/456')).toBe(true)
			expect(isValidURL('https://open.spotify.com/track/abc')).toBe(true)
		})

		it('rejects texts that merely mention a supported domain', () => {
			expect(isValidURL('https://example.com/?q=deezer.com')).toBe(false)
			expect(isValidURL('httpfoo deezer.com')).toBe(false)
			expect(isValidURL('my deezer.com search')).toBe(false)
			expect(isValidURL('https://notdeezer.com/track/1')).toBe(false)
			expect(isValidURL('https://deezer.com.evil.example/track/1')).toBe(false)
		})

		it('rejects empty and non-string input', () => {
			expect(isValidURL('')).toBe(false)
			expect(isValidURL('   ')).toBe(false)
			expect(isValidURL(null)).toBe(false)
			expect(isValidURL(undefined)).toBe(false)
		})
	})

	describe('convertDuration', () => {
		it('converts seconds in the correct format', () => {
			expect(convertDuration(120)).toBe('2:00')
			expect(convertDuration(60)).toBe('1:00')
			expect(convertDuration(30)).toBe('0:30')
		})
	})

	describe('convertDurationSeparated', () => {
		it('converts seconds in the correct format', () => {
			expect(convertDurationSeparated(120)).toStrictEqual([0, 2, 0])
			expect(convertDurationSeparated(60)).toStrictEqual([0, 1, 0])
			expect(convertDurationSeparated(30)).toStrictEqual([0, 0, 30])
		})
	})
})
