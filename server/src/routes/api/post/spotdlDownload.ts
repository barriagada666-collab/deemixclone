import { ApiHandler } from '../../../types'

const path: ApiHandler['path'] = '/spotdlDownload'
const ENGINE_CHOICES = ['auto', 'spotdl', 'native']

const handler: ApiHandler['handler'] = (req, res) => {
	const engine = req.app.get('spotdl')
	const url = typeof req.body?.url === 'string' ? req.body.url : ''
	const selected = Array.isArray(req.body?.selected)
		? req.body.selected.filter((value: any) => typeof value === 'string')
		: []
	const engineChoice = ENGINE_CHOICES.includes(req.body?.engine) ? req.body.engine : 'auto'

	try {
		const job = engine.enqueue({ url, selected, engine: engineChoice })
		res.send(job)
	} catch (e: any) {
		res.status(typeof e?.status === 'number' ? e.status : 500).send({
			error: e?.message ?? 'No se pudo iniciar la descarga'
		})
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
