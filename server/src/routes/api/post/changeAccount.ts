import { RequestHandler } from 'express'
// @ts-expect-error
import { Deezer } from 'deezer-js'

import { ApiHandler } from '../../../types'
import { sessionDZ } from '../../../app'
import { logger } from '../../../helpers/logger'

const path: ApiHandler['path'] = '/changeAccount'

interface ChangeAccountQuery {
	child: number
}

const handler: RequestHandler<{}, {}, {}, ChangeAccountQuery> = (req, res) => {
	if (!req.query || !req.query.child) {
		return res.status(400).send({ errorMessage: 'No child specified', errorCode: 'CA01' })
	}

	const { child: accountNum } = req.query

	if (!sessionDZ[req.session.id]) sessionDZ[req.session.id] = new Deezer()
	const dz = sessionDZ[req.session.id]

	// REPAIR: deezer-js change_account() dereferences current_user.language
	// and throws on a fresh/not-logged-in session (was an unhandled 500 HTML).
	// The webui only calls this after login; answer 400 JSON instead.
	if (!dz.logged_in) {
		return res.status(400).send({ errorMessage: 'Not logged in', errorCode: 'CA02' })
	}

	try {
		const accountData = dz.change_account(accountNum)
		return res.status(200).send(accountData)
	} catch (e: any) {
		logger.error(e)
		return res.status(500).send({ errorMessage: 'Could not change account', errorCode: 'CA03' })
	}
}

const apiHandler: ApiHandler = { path, handler }

export default apiHandler
