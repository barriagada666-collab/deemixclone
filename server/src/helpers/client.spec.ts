import { isLoopbackAddress, isLoopbackRequest, stripSpotifySecret } from './client'

describe('isLoopbackAddress', () => {
	it.each(['127.0.0.1', '::1', '::ffff:127.0.0.1'])('accepts %s', address => {
		expect(isLoopbackAddress(address)).toBe(true)
	})

	it.each([undefined, null, '', '192.168.1.10', '::ffff:192.168.1.10', '10.0.0.1', '0.0.0.0'])(
		'rejects %p',
		address => {
			expect(isLoopbackAddress(address)).toBe(false)
		}
	)
})

describe('isLoopbackRequest', () => {
	const fakeRequest = (ip: string, remoteAddress?: string) => ({ ip, socket: { remoteAddress } }) as any

	it('accepts a request whose ip and socket are both loopback', () => {
		expect(isLoopbackRequest(fakeRequest('::ffff:127.0.0.1', '::ffff:127.0.0.1'))).toBe(true)
		expect(isLoopbackRequest(fakeRequest('127.0.0.1', '127.0.0.1'))).toBe(true)
	})

	it('rejects a forwarded remote ip even when the socket is local (reverse proxy)', () => {
		expect(isLoopbackRequest(fakeRequest('203.0.113.5', '127.0.0.1'))).toBe(false)
	})

	it('rejects a remote socket even when ip was spoofed as loopback', () => {
		expect(isLoopbackRequest(fakeRequest('127.0.0.1', '203.0.113.5'))).toBe(false)
	})
})

describe('stripSpotifySecret', () => {
	it('removes the client secret and the SDK access token, keeping the rest', () => {
		const credentials = {
			clientId: 'my-id',
			clientSecret: 'my-secret',
			accessToken: 'bearer-token',
			fallbackSearch: true
		}

		expect(stripSpotifySecret(credentials)).toEqual({ clientId: 'my-id', fallbackSearch: true })
	})

	it('does not mutate the input object', () => {
		const credentials = { clientId: 'my-id', clientSecret: 'my-secret' }
		stripSpotifySecret(credentials)
		expect(credentials.clientSecret).toBe('my-secret')
	})

	it('returns non-objects untouched', () => {
		expect(stripSpotifySecret(undefined)).toBeUndefined()
		expect(stripSpotifySecret(null as any)).toBeNull()
	})
})
