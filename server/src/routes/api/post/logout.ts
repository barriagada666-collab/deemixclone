// @ts-expect-error
import { Deezer } from 'deezer-js'
import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { resetLoginCredentials } from '../../../helpers/loginStorage'

const path: ApiHandler['path'] = '/logout'

const handler: ApiHandler['handler'] = (req, res) => {
	// REPAIR (#10/#low): drop the session entry entirely (sweep handles the
	// rest) and reset stored credentials BEFORE responding, so a failure
	// cannot happen after headers are sent.
	delete sessionDZ[req.session.id]
	if (req.app.get('isSingleUser')) {
		try {
			resetLoginCredentials()
		} catch (e: any) {
			// logged below via logger in helpers if needed; never fail logout
		}
	}
	res.send({ logged_out: true })
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
