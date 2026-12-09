import { appSendGet } from '../../../../tests/utils'

// REPAIR: (1) the old URLs used a second '?' instead of '&' for parameters;
// (2) positive cases hit the live Deezer API, so they are opt-in
// (DEEMIX_LIVE_TESTS=1). The 400 validation cases run offline always.
const live = process.env.DEEMIX_LIVE_TESTS === '1'

describe('albumSearch requests', () => {
	it('should respond 400 to calls without term', async () => {
		const batchCalls = [
			'/api/album-search/',
			'/api/album-search/?start=10',
			'/api/album-search/?ack=aa',
			'/api/album-search/?ack=aa&start=10',
			'/api/album-search/?ack=aa&start=10&nb=34'
		]

		for (const uri of batchCalls) {
			const res = await appSendGet(uri)
			expect(res.status).toBe(400)
		}
	})

	;(live ? it : it.skip)('should respond 200 to calls with term', async () => {
		const batchCalls = [
			'/api/album-search/?term=eminem',
			'/api/album-search/?term=eminem&start=10',
			'/api/album-search/?term=eminem&ack=aa',
			'/api/album-search/?term=eminem&ack=aa&start=10',
			'/api/album-search/?term=eminem&ack=aa&start=10&nb=34'
		]

		for (const uri of batchCalls) {
			const res = await appSendGet(uri)
			expect(res.status).toBe(200)
		}
	})

	;(live ? it : it.skip)('should respond the desired search result', async () => {
		const res = (await appSendGet('/api/album-search/?term=eminem')).body

		expect(res.data.data.length).not.toBe(0)
	})
})
