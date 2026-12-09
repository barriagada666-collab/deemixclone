import { appSendPost } from '../../../../tests/utils'

// REPAIR: loginArl reads the ARL from the JSON body (as the webui sends it),
// not from the query string the old spec used. Live Deezer login tests need
// network + a real DEEZER_ARL, so they are opt-in (DEEMIX_LIVE_TESTS=1)
// instead of making the default suite depend on Deezer's availability.
const live = process.env.DEEMIX_LIVE_TESTS === '1'

describe('loginArl requests', () => {
	it('should respond 400 to calls without arl', async () => {
		const batchCalls: any[] = [{}, { dummy: 'test' }, { email: 'aaa@aa.com' }]

		for (const body of batchCalls) {
			const res = await appSendPost('/api/loginArl/', body)
			expect(res.status).toBe(400)
		}
	})

	;(live ? it : it.skip)('should login using ARL', async () => {
		const response = await appSendPost('/api/loginArl/', { arl: process.env.DEEZER_ARL })

		expect(response.status).toBe(200)
		expect(response.body.status).toBeTruthy()
	})

	;(live ? it : it.skip)('should not login using wrong ARL', async () => {
		const response = await appSendPost('/api/loginArl/', { arl: 'abcdef1234' })

		expect(response.status).toBe(200)
		expect(response.body.status).toBeFalsy()
	})
})
