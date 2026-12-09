import { RequestHandler } from 'express'
// @ts-expect-error
import { Deezer } from 'deezer-js'
import { sessionDZ, sanitizeUser, sanitizeUsers } from '../../../app'
import { ApiHandler } from '../../../types'
import { logger } from '../../../helpers/logger'
import { saveLoginCredentials, resetLoginCredentials } from '../../../helpers/loginStorage'

export interface RawLoginArlBody {
	arl: string
	child?: number
}

const LoginStatus = {
	NOT_AVAILABLE: -1,
	FAILED: 0,
	SUCCESS: 1,
	ALREADY_LOGGED: 2,
	FORCED_SUCCESS: 3
}

const path: ApiHandler['path'] = '/loginArl'

const handler: RequestHandler<{}, {}, RawLoginArlBody, {}> = async (req, res, _) => {
	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const deemix = req.app.get('deemix')
	const dz = sessionDZ[req.session.id]
	const isSingleUser = req.app.get('isSingleUser')

	if (!req.body) {
		return res.status(400).send()
	}

	if (typeof req.body.arl !== 'string' || !req.body.arl.trim()) {
		return res.status(400).send()
	}

	const loginParams: (string | number)[] = [req.body.arl]

	// REPAIR: child=0 (default account) is now honoured explicitly instead
	// of being dropped by the truthiness check.
	if (req.body.child !== undefined && req.body.child !== null) {
		loginParams.push(req.body.child)
	}

	let response

	if (process.env.NODE_ENV !== 'test') {
		if (!dz.logged_in) {
			try {
				response = await dz.login_via_arl(...loginParams)
			} catch (e) {
				logger.error(e)
				response = false
			}
			response = response ? 1 : 0
		} else {
			response = LoginStatus.ALREADY_LOGGED
		}
	} else {
		const testDz = new Deezer()
		response = await testDz.login_via_arl(...loginParams)
	}
	if (response === LoginStatus.FAILED) sessionDZ[req.session.id] = new Deezer()
	// REPAIR: isDeezerAvailable returns 'yes'|'no'|'no-network' (always
	// truthy) — the old `!await` check never fired. Compare explicitly.
	if ((await deemix.isDeezerAvailable()) !== 'yes') response = LoginStatus.NOT_AVAILABLE
	const returnValue = {
		status: response,
		arl: req.body.arl,
		// REPAIR (#14): strip license_token/internal fields before sending.
		user: sanitizeUser(dz.current_user),
		childs: sanitizeUsers(dz.childs),
		currentChild: dz.selected_account
	}

	if (response !== LoginStatus.NOT_AVAILABLE && response !== LoginStatus.FAILED) {
		void deemix.startQueue(dz).catch((e: any) => logger.error(e))
		if (isSingleUser)
			saveLoginCredentials({
				accessToken: null,
				arl: returnValue.arl
			})
	} else if (isSingleUser) resetLoginCredentials()
	return res.status(200).send(returnValue)
}

const apiHandler = { path, handler }

export default apiHandler
