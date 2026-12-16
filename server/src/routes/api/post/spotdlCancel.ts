import { ApiHandler } from '../../../types'

const path: ApiHandler['path'] = '/spotdlCancel'

const handler: ApiHandler['handler'] = (req, res) => {
	const engine = req.app.get('spotdl')
	const uuid = typeof req.body?.uuid === 'string' ? req.body.uuid : ''
	res.send({ result: uuid ? engine.cancel(uuid) : false })
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
