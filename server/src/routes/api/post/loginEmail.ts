import { ApiHandler } from '../../../types'
import { getAccessToken, getArlFromAccessToken } from '../../../app'
import { saveLoginCredentials } from '../../../helpers/loginStorage'
import { logger } from '../../../helpers/logger'

const path = '/loginEmail'

const handler: ApiHandler['handler'] = async (req, res) => {
	const isSingleUser = req.app.get('isSingleUser')
	// REPAIR: guard missing body/credentials and deemix failures with JSON
	// errors instead of throwing (which hung/crashed the request).
	const { email, password } = req.body ?? {}
	let { accessToken } = req.body ?? {}

	if (!accessToken && (!email || !password)) {
		return res.status(400).send({ error: 'Missing email/password', accessToken: undefined, arl: undefined })
	}

	try {
		if (!accessToken) {
			accessToken = await getAccessToken(email, password)
			if (accessToken === 'undefined') accessToken = undefined
		}
		let arl
		if (accessToken) arl = await getArlFromAccessToken(accessToken)

		if (isSingleUser && accessToken)
			saveLoginCredentials({
				accessToken,
				arl: arl || null
			})

		return res.send({ accessToken, arl })
	} catch (e: any) {
		logger.error(e)
		return res.status(500).send({ error: 'Login failed', accessToken: undefined, arl: undefined })
	}
}

const apiHandler = { path, handler }

export default apiHandler
