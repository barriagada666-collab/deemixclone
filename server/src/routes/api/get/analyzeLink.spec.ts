import { appSendGet } from '../../../../tests/utils'

// "Not supported" / missing-term cases are answered locally (link parsing is
// pure string work). Positive cases query the live Deezer API and are opt-in
// via DEEMIX_LIVE_TESTS=1.
const live = process.env.DEEMIX_LIVE_TESTS === '1'

describe('analyzeLink requests', () => {
	it('should respond with an error to calls with not supported term', async () => {
		const res = await appSendGet('/api/analyzeLink/?term=https://www.deezer.com/en/artist/15166511')

		expect(res.status).toBe(400)
		expect(res.body.errorMessage).toBe('Not supported')
	})

	it('should respond 400 when term is missing', async () => {
		const res = await appSendGet('/api/analyzeLink/')

		expect(res.status).toBe(400)
	})

	;(live ? it : it.skip)('should respond 200 to calls with supported term', async () => {
		const res = await appSendGet('/api/analyzeLink/?term=https://www.deezer.com/en/album/100896762')

		expect(res.status).toBe(200)
	})

	;(live ? it : it.skip)('should respond album analyzed data', async () => {
		const res = await appSendGet('/api/analyzeLink/?term=https://www.deezer.com/en/album/100896762')

		expect(res.body.type).toBe('album')
		expect(res.body.artist.name).toBe('Lil Nas X')
	})

	;(live ? it : it.skip)('should respond track analyzed data', async () => {
		const res = await appSendGet('/api/analyzeLink/?term=https://www.deezer.com/en/track/1283264142')

		expect(res.body.type).toBe('track')
		expect(res.body.artist.name).toBe('Lil Nas X')
	})
})
