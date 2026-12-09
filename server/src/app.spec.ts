import { parseVersionString, compareVersions } from './app'
import { normalizePort } from './helpers/port'

describe('parseVersionString', () => {
	it('parses a well-formed version', () => {
		expect(parseVersionString('2022.12.14-r123.abc123def4')).toEqual({
			year: 2022,
			month: 12,
			day: 14,
			revision: 123,
			commit: 'abc123def4'
		})
	})

	it.each([null, 'continuous', 'NotFound', '', 'garbage', '2022.12.14', 'v1.2.3'])('returns null for %p', version => {
		expect(parseVersionString(version as any)).toBeNull()
	})
})

describe('compareVersions', () => {
	const v = (s: string) => parseVersionString(s)!

	it('orders by year, then month/day, then revision', () => {
		expect(compareVersions(v('2023.1.1-r1.a'), v('2022.12.31-r99.z'))).toBeGreaterThan(0)
		expect(compareVersions(v('2022.12.14-r2.a'), v('2022.12.14-r1.z'))).toBeGreaterThan(0)
		expect(compareVersions(v('2022.12.14-r1.a'), v('2022.12.14-r2.z'))).toBeLessThan(0)
	})

	it('is 0 for identical versions and non-zero for a different commit', () => {
		expect(compareVersions(v('2022.12.14-r1.abc'), v('2022.12.14-r1.abc'))).toBe(0)
		expect(compareVersions(v('2022.12.14-r1.abd'), v('2022.12.14-r1.abc'))).not.toBe(0)
	})
})

describe('normalizePort', () => {
	it('parses numeric ports', () => {
		expect(normalizePort('6595')).toBe(6595)
		expect(normalizePort('0')).toBe(0)
	})

	it('keeps named pipes as strings and rejects negatives', () => {
		expect(normalizePort('\\\\.\\pipe\\deemix')).toBe('\\\\.\\pipe\\deemix')
		expect(normalizePort('-1')).toBe(false)
	})

	it('rejects out-of-range ports instead of crashing listen()', () => {
		expect(normalizePort('65536')).toBe(false)
		expect(normalizePort('99999')).toBe(false)
		expect(normalizePort('65535')).toBe(65535)
	})
})
