import fs from 'fs'
// @ts-expect-error
import deemix from 'deemix'
import { LoginFile } from '../types'

const configFolder = deemix.utils.localpaths.getConfigFolder()

const DEFAULTS: LoginFile = {
	accessToken: null,
	arl: null
}

let loginData: LoginFile = {
	accessToken: null,
	arl: null
}

export function loadLoginCredentials() {
	fs.mkdirSync(configFolder, { recursive: true })
	if (!fs.existsSync(configFolder + 'login.json')) resetLoginCredentials()

	try {
		const parsed = JSON.parse(fs.readFileSync(configFolder + 'login.json').toString())
		// REPAIR: null/array/scalar JSON used to poison loginData forever.
		loginData =
			parsed && typeof parsed === 'object' && !Array.isArray(parsed)
				? { accessToken: parsed.accessToken ?? null, arl: parsed.arl ?? null }
				: JSON.parse(JSON.stringify(DEFAULTS))
	} catch (e: any) {
		if (e.name === 'SyntaxError') resetLoginCredentials()
	}
}

export function getLoginCredentials(): LoginFile {
	if (!loginData.arl) loadLoginCredentials()
	return loginData
}

export function saveLoginCredentials(newLogin: LoginFile) {
	if (newLogin.arl) loginData.arl = newLogin.arl
	if (newLogin.accessToken) loginData.accessToken = newLogin.accessToken
	fs.mkdirSync(configFolder, { recursive: true })
	fs.writeFileSync(configFolder + 'login.json', JSON.stringify(loginData, null, 2), { mode: 0o600 })
}

export function resetLoginCredentials() {
	fs.mkdirSync(configFolder, { recursive: true })
	fs.writeFileSync(configFolder + 'login.json', JSON.stringify(DEFAULTS, null, 2), { mode: 0o600 })
	loginData = JSON.parse(JSON.stringify(DEFAULTS))
}
