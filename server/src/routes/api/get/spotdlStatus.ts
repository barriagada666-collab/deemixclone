import { ApiHandler } from '../../../types'

const path: ApiHandler['path'] = '/spotdlStatus'

const handler: ApiHandler['handler'] = (req, res) => {
	const engine = req.app.get('spotdl')
	res.send(engine.getStatus())
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
