import type { Application, NextFunction, Request, Response } from 'express'
import type { ApiHandler } from '../../types'
import { logger } from '../../helpers/logger'
import getEndpoints from './get'
import deleteEndpoints from './delete'
import postEndpoints from './post'
import patchEndpoints from './patch'

const prependApiPath = (path: string) => `*/api${path}`

interface Method {
	method: string
	endpoints: ApiHandler[]
}

const methods: Method[] = [
	{
		method: 'get',
		endpoints: getEndpoints
	},
	{
		method: 'delete',
		endpoints: deleteEndpoints
	},
	{
		method: 'post',
		endpoints: postEndpoints
	},
	{
		method: 'patch',
		endpoints: patchEndpoints
	}
]

// REPAIR (#2/#12): Express 4 does not catch async rejections — an async
// handler that throws hung the request forever (and crashed the process via
// winston handleRejections). Wrap every handler so rejections become next(err),
// and answer with JSON from a terminal error middleware (never Express' HTML).
function wrapHandler(handler: ApiHandler['handler']) {
	return (req: Request, res: Response, next: NextFunction) => {
		Promise.resolve(handler(req, res, next)).catch(next)
	}
}

function jsonErrorHandler(err: any, _req: Request, res: Response, _next: NextFunction) {
	const status = typeof err?.status === 'number' && err.status >= 400 && err.status < 600 ? err.status : 500
	if (status >= 500) logger.error(err)
	if (res.headersSent) return
	res.status(status).send({
		error: status >= 500 ? 'Internal server error' : err?.message || 'Request error'
	})
}

export function registerApis(app: Application) {
	methods.forEach(({ method, endpoints }) => {
		endpoints.forEach(endpoint => {
			// @ts-expect-error
			app[method](prependApiPath(endpoint.path), wrapHandler(endpoint.handler))
		})
	})

	// Fallback, for SPA mode
	app.get('*/api*', (_, res) => {
		res.status(404).send({ error: "API endpoint doesn't exist" })
	})

	// Terminal JSON error handler (also catches body-parser failures).
	app.use(jsonErrorHandler)
}
