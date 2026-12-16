import request from 'supertest'
import { app } from '../../../tests/utils'

describe('spotdl API', () => {
	it('reports the tools and the job list', async () => {
		const result = await request(app).get('/api/spotdlStatus')

		expect(result.status).toBe(200)
		expect(result.body.tools).toEqual(
			expect.objectContaining({
				spotdl: expect.objectContaining({ name: 'spotdl' }),
				ytdlp: expect.objectContaining({ name: 'yt-dlp' }),
				ffmpeg: expect.objectContaining({ name: 'ffmpeg' })
			})
		)
		expect(Array.isArray(result.body.jobs)).toBe(true)
	})

	it('rejects a link that is not a Spotify collection', async () => {
		const result = await request(app).post('/api/spotdlDownload').send({ url: 'https://example.com/track/x' })

		expect(result.status).toBe(400)
		expect(result.body.error).toMatch(/no soportado/i)
	})

	it('ignores cancelling an unknown job', async () => {
		const result = await request(app).post('/api/spotdlCancel').send({ uuid: 'nope' })

		expect(result.body).toEqual({ result: false })
	})
})
