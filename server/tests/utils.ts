import { Application } from 'express'
import request from 'supertest'
import { DeemixServer } from '../src/server'

// REPAIR: the old utils imported a named `app` export from '../src/app' that
// stopped existing in the DeemixServer refactor, so 5/6 suites failed to even
// load. Build a real DeemixServer (NODE_ENV=test: it does not listen) once.
const testServer = new DeemixServer('127.0.0.1', '0', '/', false)
testServer.init()

export const app: Application = testServer.app
export const server = testServer

export const sendGet = (application: Application) => (uri: string) => request(application).get(uri).send()

export const sendPost = (application: Application) => (uri: string, body?: any) =>
	request(application).post(uri).send(body)

export const appSendGet = sendGet(app)
export const appSendPost = sendPost(app)
