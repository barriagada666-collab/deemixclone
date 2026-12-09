import { appSendPost } from '../../../../tests/utils'

// REPAIR: changeAccount is registered as POST (see post/index.ts) but the old
// spec called it with GET. The 200 path needs a logged-in Deezer session
// (deezer-js change_account crashes otherwise), so offline we assert the
// repaired 400 JSON instead of an unhandled 500; DEEMIX_LIVE_TESTS=1 with a
// logged-in session covers the happy path via the loginArl live tests.
describe('changeAccount requests', () => {
	it('should respond 400 to calls without child number', async () => {
		const res = await appSendPost('/api/changeAccount/')

		expect(res.status).toBe(400)
		expect(res.body.errorCode).toBe('CA01')
	})

	it('should respond 400 JSON when not logged in (no crash)', async () => {
		const res = await appSendPost('/api/changeAccount/?child=1')

		expect(res.status).toBe(400)
		expect(res.body.errorCode).toBe('CA02')
	})
})
