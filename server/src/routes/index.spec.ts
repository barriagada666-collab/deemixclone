import { appSendGet, appSendPost } from '../../tests/utils'
import request from 'supertest'
import { app } from '../../tests/utils'

describe('root path requests', () => {
	it('responds 200 with the webui index to GET /', async () => {
		const result = await appSendGet('/')

		expect(result.status).toBe(200)
		expect(result.text).toContain('<div id="app">')
	})

	it('responds 404 to POST /', async () => {
		const result = await appSendPost('/')

		expect(result.status).toBe(404)
	})

	it('responds 404 to PATCH /', async () => {
		const result = await request(app).patch('/').send()

		expect(result.status).toBe(404)
	})

	it('responds 404 to DELETE /', async () => {
		const result = await request(app).delete('/').send()

		expect(result.status).toBe(404)
	})

	// REPAIR: the old spec expected a 302 redirect to '/', but the current
	// server implements an SPA fallback (any unknown GET serves index.ejs and
	// vue-router handles the path client-side, incl. reverse-proxy bases).
	it('serves the SPA index for unknown client-side routes', async () => {
		const result = await appSendGet('/settings')

		expect(result.status).toBe(200)
		expect(result.text).toContain('<div id="app">')
	})

	it('does not allow path traversal out of the webui folder', async () => {
		const result = await appSendGet('/js/../../package.json')

		expect(result.status).not.toBe(200)
		expect(result.text).not.toContain('"deemix-gui"')
	})
})
