import fs from 'fs'
import { sep, join } from 'path'
import { randomUUID } from 'crypto'
// @ts-expect-error
import deemix from 'deemix'
import { Settings, Listener } from './types'
import { NotLoggedIn, CantStream } from './helpers/errors'

import { GUI_PACKAGE } from './helpers/paths'
import { logger } from './helpers/logger'

// Types
const Downloader = deemix.downloader.Downloader
const { Single, Collection, Convertable } = deemix.types.downloadObjects

// Functions
export const getAccessToken = deemix.utils.deezer.getAccessToken
export const getArlFromAccessToken = deemix.utils.deezer.getArlFromAccessToken

// Constants
export const configFolder: string = deemix.utils.localpaths.getConfigFolder()
export const defaultSettings: Settings = deemix.settings.DEFAULTS
export const deemixVersion = require('../node_modules/deemix/package.json').version

function readGuiVersion(): string {
	try {
		const version = JSON.parse(String(fs.readFileSync(GUI_PACKAGE))).version
		return version === '0.0.0' ? 'continuous' : version
	} catch {
		return 'continuous'
	}
}
export const currentVersion = readGuiVersion()

/** mkdir -p without the existsSync/mkdirSync race. */
export function ensureDir(dir: string) {
	fs.mkdirSync(dir, { recursive: true })
}

/** Unlink that never throws when the file is already gone. */
export function safeUnlink(file: string) {
	fs.rmSync(file, { force: true })
}

/** Atomic JSON write (tmp + rename): a crash mid-write never truncates queue files. */
export function writeJsonAtomic(file: string, data: unknown) {
	const tmp = `${file}.tmp-${process.pid}`
	fs.writeFileSync(tmp, JSON.stringify(data))
	fs.renameSync(tmp, file)
}

/** Native fetch (Node >= 18) with an overall timeout. Replaces `got`. */
async function fetchText(url: string, headers?: Record<string, string>): Promise<string> {
	const response = await fetch(url, {
		headers,
		redirect: 'follow',
		signal: AbortSignal.timeout(15_000)
	})
	if (!response.ok) throw new Error(`GET ${url} failed with HTTP ${response.status}`)
	return response.text()
}

export interface ParsedVersion {
	year: number
	month: number
	day: number
	revision: number
	commit: string
}

/** Pure parser for `<year>.<month>.<day>-r<revision>.<commit>` versions. */
export function parseVersionString(version: string | null): ParsedVersion | null {
	if (version === null || version === 'continuous' || version === 'NotFound') return null
	const match = version.match(/^(\d+)\.(\d+)\.(\d+)-r(\d+)\.(.+)$/)
	if (!match) return null
	return {
		year: parseInt(match[1], 10),
		month: parseInt(match[2], 10),
		day: parseInt(match[3], 10),
		revision: parseInt(match[4], 10),
		commit: match[5] || ''
	}
}

/** Pure version comparison: a > b, b > a, 0 when indistinguishable from the strings. */
export function compareVersions(a: ParsedVersion, b: ParsedVersion): number {
	for (const key of ['year', 'month', 'day', 'revision'] as const) {
		if (a[key] !== b[key]) return a[key] - b[key]
	}
	return a.commit === b.commit ? 0 : 1
}

export const sessionDZ: any = {}

// REPAIR (#10): sessionDZ entries were never evicted (unbounded growth of
// Deezer instances, one per session id ever seen). Track last-seen per
// session and sweep entries idle longer than the session store lifetime.
const sessionLastSeen = new Map<string, number>()
const SESSION_MAX_IDLE_MS = 24 * 60 * 60 * 1000

export function touchSessionDZ(sessionId: string | undefined) {
	if (!sessionId) return
	sessionLastSeen.set(sessionId, Date.now())
	if (sessionLastSeen.size > 1000) sweepSessionDZ()
}

export function sweepSessionDZ() {
	const cutoff = Date.now() - SESSION_MAX_IDLE_MS
	for (const [id, lastSeen] of sessionLastSeen) {
		if (lastSeen < cutoff) {
			delete sessionDZ[id]
			sessionLastSeen.delete(id)
		}
	}
}

/**
 * REPAIR (#14): dz.current_user / dz.childs contain `license_token` (and
 * other internals) that the webui never uses. Strip everything except the
 * fields the GUI actually reads before sending user objects over HTTP.
 */
const USER_FIELDS = [
	'id',
	'name',
	'picture',
	'country',
	'can_stream_hq',
	'can_stream_lossless',
	'loved_tracks',
	'parent_id',
	'parent_name',
	'is_verified',
	'user_id'
] as const

export function sanitizeUser(user: any): any {
	if (!user || typeof user !== 'object') return {}
	const clean: Record<string, any> = {}
	for (const field of USER_FIELDS) {
		if (field in user) clean[field] = user[field]
	}
	return clean
}

export function sanitizeUsers(users: any): any {
	return Array.isArray(users) ? users.map(sanitizeUser) : users
}

export class DeemixApp {
	queueOrder: string[]
	queue: any
	currentJob: any
	cancelledUuids: Set<string>

	deezerAvailable: string | null
	latestVersion: string | null

	plugins: any
	settings: any

	listener: Listener

	constructor(listener: Listener) {
		this.settings = deemix.settings.load(configFolder)

		this.queueOrder = []
		this.queue = {}
		this.currentJob = null
		this.cancelledUuids = new Set()

		this.plugins = {
			// eslint-disable-next-line new-cap
			spotify: new deemix.plugins.spotify()
		}
		this.deezerAvailable = null
		this.latestVersion = null
		this.listener = listener

		this.plugins.spotify.setup()
		this.restrictSpotifyConfigPermissions()
		this.restoreQueueFromDisk()
	}

	async isDeezerAvailable(): Promise<string> {
		// REPAIR: a transient 'no-network' result is no longer cached forever.
		if (this.deezerAvailable === null || this.deezerAvailable === 'no-network') {
			let body: string
			try {
				// NOTE: TLS verification is intentionally NOT disabled here.
				// The previous got-based code used rejectUnauthorized:false,
				// which made this check trivially MITM-able.
				body = await fetchText('https://www.deezer.com/', {
					Cookie: 'dz_lang=en; Domain=deezer.com; Path=/; Secure; hostOnly=false;'
				})
			} catch (e) {
				logger.error(e)
				this.deezerAvailable = 'no-network'
				return this.deezerAvailable
			}
			const title = body.match(/<title[^>]*>([^<]+)<\/title>/)?.[1]?.trim() ?? ''
			this.deezerAvailable = title !== 'Deezer will soon be available in your country.' ? 'yes' : 'no'
		}
		return this.deezerAvailable
	}

	async getLatestVersion(force = false): Promise<string | null> {
		// REPAIR: a transient 'NotFound' is no longer cached forever.
		if (
			(this.latestVersion === null || this.latestVersion === 'NotFound' || force) &&
			!this.settings.disableUpdateCheck
		) {
			try {
				this.latestVersion = (await fetchText('https://deemix.app/gui/latest')).trim()
			} catch (e) {
				logger.error(e)
				this.latestVersion = 'NotFound'
				return this.latestVersion
			}
		}
		return this.latestVersion
	}

	parseVersion(version: string | null): ParsedVersion | null {
		return parseVersionString(version)
	}

	isUpdateAvailable(): boolean {
		const current = this.parseVersion(currentVersion)
		const latest = this.parseVersion(this.latestVersion)
		if (current === null || latest === null) return false
		const cmp = compareVersions(latest, current)
		// Same numeric version but a different commit also counts as an update
		// (preserves the behaviour of the original hand-rolled comparison).
		return cmp > 0 || (cmp === 1 && latest.commit !== current.commit)
	}

	getSettings(): any {
		return { settings: this.settings, defaultSettings, spotifySettings: this.plugins.spotify.getSettings() }
	}

	saveSettings(newSettings: any, newSpotifySettings: any) {
		newSettings.executeCommand = this.settings.executeCommand
		deemix.settings.save(newSettings, configFolder)
		this.settings = newSettings

		// REPAIR: an empty or partial spotifySettings payload (a client that never
		// received the secret, an old caller, `{}`) used to overwrite the stored
		// credentials with undefined: Spotify was disabled, the secret was erased
		// from config.json and `fallbackSearch` was reset. Merge with what is
		// stored instead: the secret is only replaced when one is actually sent,
		// or cleared when the client id is.
		const current = this.plugins.spotify.getSettings() ?? {}
		const incoming = newSpotifySettings && typeof newSpotifySettings === 'object' ? newSpotifySettings : ({} as any)
		const clientId = typeof incoming.clientId === 'string' ? incoming.clientId.trim() : (current.clientId ?? '')
		let clientSecret = typeof incoming.clientSecret === 'string' ? incoming.clientSecret.trim() : ''
		if (!clientSecret && clientId) clientSecret = current.clientSecret ?? ''
		const merged: any = { ...current, ...incoming, clientId, clientSecret }
		// The SDK injects its short-lived bearer token into the shared credentials
		// object; it is re-created on every grant and must not be persisted.
		delete merged.accessToken
		this.plugins.spotify.saveSettings(merged)
		this.restrictSpotifyConfigPermissions()
	}

	/**
	 * The Spotify plugin writes clientId/clientSecret in plain text with the
	 * default umask. Keep the file readable by the owner only (best effort:
	 * no-op on Windows or filesystems without POSIX permissions).
	 */
	restrictSpotifyConfigPermissions() {
		try {
			const file = join(this.plugins.spotify.configFolder, 'config.json')
			if (fs.existsSync(file)) fs.chmodSync(file, 0o600)
		} catch (e: any) {
			logger.debug(`Could not restrict Spotify config permissions: ${e?.message ?? e}`)
		}
	}

	getQueue() {
		const result: any = {
			queue: this.queue,
			queueOrder: this.queueOrder
		}
		if (this.currentJob && this.currentJob !== true) {
			result.current = this.currentJob.downloadObject.getSlimmedDict()
		}
		return result
	}

	async addToQueue(dz: any, url: string[], bitrate: number, retry: boolean = false) {
		if (!dz.logged_in) throw new NotLoggedIn()
		if (
			!this.settings.feelingLucky &&
			((!dz.current_user.can_stream_lossless && bitrate === 9) || (!dz.current_user.can_stream_hq && bitrate === 3))
		)
			throw new CantStream(bitrate)

		let downloadObjs: any[] = []
		const downloadErrors: any[] = []
		let link: string = ''
		const requestUUID = randomUUID()

		if (url.length > 1) {
			this.listener.send('startGeneratingItems', { uuid: requestUUID, total: url.length })
		}

		for (let i = 0; i < url.length; i++) {
			link = url[i]
			logger.info(`Adding ${link} to queue`)
			let downloadObj
			try {
				downloadObj = await deemix.generateDownloadObject(dz, link, bitrate, this.plugins, this.listener)
			} catch (e) {
				downloadErrors.push(e)
			}
			if (Array.isArray(downloadObj)) {
				downloadObjs = downloadObjs.concat(downloadObj)
			} else if (downloadObj) downloadObjs.push(downloadObj)
		}

		if (downloadErrors.length) {
			downloadErrors.forEach((e: any) => {
				if (!e.errid) logger.error(e)
				this.listener.send('queueError', { link: e.link, error: e.message, errid: e.errid })
			})
		}

		if (url.length > 1) {
			this.listener.send('finishGeneratingItems', { uuid: requestUUID, total: downloadObjs.length })
		}

		const slimmedObjects: any[] = []

		downloadObjs.forEach((downloadObj: any) => {
			try {
				// Check if element is already in queue
				if (Object.keys(this.queue).includes(downloadObj.uuid) && !retry) {
					this.listener.send('alreadyInQueue', downloadObj.getEssentialDict())
					return
				}

				// REPAIR (#9): serialize everything BEFORE mutating state or
				// disk, so a failure cannot leave a half-persisted item whose
				// uuid is in queueOrder but has no file (or vice versa).
				const essential = downloadObj.getEssentialDict()
				const savedObject = downloadObj.toDict()
				savedObject.status = 'inQueue'
				const slimmed = downloadObj.getSlimmedDict()

				ensureDir(configFolder + 'queue')
				writeJsonAtomic(configFolder + `queue${sep}${downloadObj.uuid}.json`, savedObject)

				this.queueOrder.push(downloadObj.uuid)
				essential.status = 'inQueue'
				this.queue[downloadObj.uuid] = essential
				writeJsonAtomic(configFolder + `queue${sep}order.json`, this.queueOrder)

				slimmedObjects.push(slimmed)
			} catch (e: any) {
				logger.error(e)
				this.listener.send('queueError', { link: downloadObj?.uuid, error: e?.message })
			}
		})
		if (slimmedObjects.length === 1) this.listener.send('addedToQueue', slimmedObjects[0])
		else this.listener.send('addedToQueue', slimmedObjects)

		void this.startQueue(dz).catch((e: any) => logger.error(e))
		return slimmedObjects
	}

	async startQueue(dz: any): Promise<any> {
		// REPAIR (#1/#4): every per-item failure (corrupt queue file, converter
		// rejection, Downloader.start() network/disk errors) is caught here,
		// the item is marked failed, currentJob is ALWAYS reset in finally,
		// and the loop continues. Previously a single failure left
		// currentJob stuck (queue dead until restart) and the unhandled
		// rejection killed the process via winston handleRejections.
		while (true) {
			if (this.currentJob !== null || this.queueOrder.length === 0) {
				return null
			}
			this.currentJob = true // lock currentJob

			let currentUUID = ''
			try {
				let found = false
				while (this.queueOrder.length > 0) {
					currentUUID = this.queueOrder.shift() || ''
					if (this.queue[currentUUID] !== undefined) {
						found = true
						break
					}
				}
				if (!found) {
					writeJsonAtomic(configFolder + `queue${sep}order.json`, this.queueOrder)
					return null
				}

				this.queue[currentUUID].status = 'downloading'
				const currentItem: any = JSON.parse(fs.readFileSync(configFolder + `queue${sep}${currentUUID}.json`).toString())

				let downloadObject: any
				switch (currentItem.__type__) {
					case 'Single':
						downloadObject = new Single(currentItem)
						break
					case 'Collection':
						downloadObject = new Collection(currentItem)
						break
					case 'Convertable': {
						downloadObject = new Convertable(currentItem)
						const plugin = this.plugins[downloadObject.plugin]
						if (!plugin?.convert) throw new Error(`Missing converter plugin: ${downloadObject.plugin}`)
						downloadObject = await plugin.convert(dz, downloadObject, this.settings, this.listener)
						// REPAIR (#4): the item may have been cancelled while
						// converting (currentJob is still the `true` sentinel, so
						// marking downloadObject.isCanceled was impossible). Re-check
						// the cancellation set and queue presence before persisting
						// or starting anything.
						if (this.cancelledUuids.has(currentUUID) || this.queue[currentUUID] === undefined) {
							logger.info(`Skipping cancelled item ${currentUUID} after conversion`)
							continue
						}
						writeJsonAtomic(configFolder + `queue${sep}${downloadObject.uuid}.json`, {
							...downloadObject.toDict(),
							status: 'inQueue'
						})
						break
					}
					default:
						logger.error(`Unknown download object type: ${currentItem.__type__}`)
						delete this.queue[currentUUID]
						safeUnlink(configFolder + `queue${sep}${currentUUID}.json`)
						continue
				}

				if (this.cancelledUuids.has(currentUUID) || this.queue[currentUUID] === undefined) {
					logger.info(`Skipping cancelled item ${currentUUID}`)
					continue
				}

				this.currentJob = new Downloader(dz, downloadObject, this.settings, this.listener)
				this.listener.send('startDownload', currentUUID)
				await this.currentJob.start()

				if (!downloadObject.isCanceled && this.queue[currentUUID] !== undefined) {
					if (downloadObject.failed === downloadObject.size && downloadObject.size !== 0) {
						this.queue[currentUUID].status = 'failed'
					} else if (downloadObject.failed > 0) {
						this.queue[currentUUID].status = 'withErrors'
					} else {
						this.queue[currentUUID].status = 'completed'
					}

					const savedObject = downloadObject.getSlimmedDict()
					savedObject.status = this.queue[currentUUID].status
					this.queue[currentUUID] = savedObject
					writeJsonAtomic(configFolder + `queue${sep}${currentUUID}.json`, savedObject)
				}
			} catch (e: any) {
				logger.error(e)
				if (currentUUID && this.queue[currentUUID] !== undefined && !this.cancelledUuids.has(currentUUID)) {
					this.queue[currentUUID].status = 'failed'
					try {
						const slimmed = this.currentJob?.downloadObject?.getSlimmedDict?.()
						if (slimmed) {
							slimmed.status = 'failed'
							this.queue[currentUUID] = slimmed
						}
						if (this.queue[currentUUID]) {
							writeJsonAtomic(configFolder + `queue${sep}${currentUUID}.json`, this.queue[currentUUID])
						}
					} catch (persistError: any) {
						logger.error(persistError)
					}
				}
				this.listener.send('queueError', { link: currentUUID, error: e?.message })
			} finally {
				this.currentJob = null
				if (currentUUID) this.cancelledUuids.delete(currentUUID)
				try {
					writeJsonAtomic(configFolder + `queue${sep}order.json`, this.queueOrder)
				} catch (persistError: any) {
					logger.error(persistError)
				}
			}
		}
	}

	cancelDownload(uuid: string) {
		if (Object.keys(this.queue).includes(uuid)) {
			// REPAIR (#4): record cancellation even while converting, when
			// currentJob is still the `true` sentinel without downloadObject.
			this.cancelledUuids.add(uuid)
			switch (this.queue[uuid].status) {
				case 'downloading':
					if (this.currentJob?.downloadObject) this.currentJob.downloadObject.isCanceled = true
					this.listener.send('cancellingCurrentItem', uuid)
					break
				case 'inQueue': {
					// REPAIR (#5): indexOf may be -1 (restored items are not
					// always in queueOrder); splice(-1, 1) deleted the WRONG item.
					const orderIndex = this.queueOrder.indexOf(uuid)
					if (orderIndex >= 0) this.queueOrder.splice(orderIndex, 1)
					writeJsonAtomic(configFolder + `queue${sep}order.json`, this.queueOrder)
					// Preserve the historical fallthrough behaviour: removing an
					// in-queue item also notifies listeners (UI updates its list).
					this.listener.send('removedFromQueue', uuid)
					break
				}
				default:
					// This gets called even in the 'inQueue' case. Is this the expected behaviour? If no, de-comment the break
					this.listener.send('removedFromQueue', uuid)
					break
			}
			safeUnlink(configFolder + `queue${sep}${uuid}.json`)
			delete this.queue[uuid]
		}
	}

	cancelAllDownloads() {
		this.queueOrder = []
		let currentItem: string | null = null
		Object.values(this.queue).forEach((downloadObject: any) => {
			if (downloadObject.status === 'downloading') {
				// REPAIR (#4): also covers the converting phase (sentinel job).
				this.cancelledUuids.add(downloadObject.uuid)
				if (this.currentJob?.downloadObject) this.currentJob.downloadObject.isCanceled = true
				this.listener.send('cancellingCurrentItem', downloadObject.uuid)
				currentItem = downloadObject.uuid
			}
			safeUnlink(configFolder + `queue${sep}${downloadObject.uuid}.json`)
			delete this.queue[downloadObject.uuid]
		})
		writeJsonAtomic(configFolder + `queue${sep}order.json`, this.queueOrder)
		this.listener.send('removedAllDownloads', currentItem)
	}

	clearCompletedDownloads() {
		Object.values(this.queue).forEach((downloadObject: any) => {
			if (downloadObject.status === 'completed') {
				safeUnlink(configFolder + `queue${sep}${downloadObject.uuid}.json`)
				delete this.queue[downloadObject.uuid]
			}
		})
		this.listener.send('removedFinishedDownloads')
	}

	restoreQueueFromDisk() {
		ensureDir(configFolder + 'queue')
		const allItems: string[] = fs.readdirSync(configFolder + 'queue')
		allItems.forEach((filename: string) => {
			// REPAIR (#7): a single poisoned queue file (valid JSON but wrong
			// shape, missing sub-objects, null payload...) must never prevent
			// startup — previously it crashed DeemixServer construction on
			// every launch until the user deleted it by hand.
			try {
				if (filename === 'order.json') {
					try {
						const parsed = JSON.parse(fs.readFileSync(configFolder + `queue${sep}order.json`).toString())
						this.queueOrder = Array.isArray(parsed) ? parsed.filter((entry: any) => typeof entry === 'string') : []
					} catch {
						this.queueOrder = []
						writeJsonAtomic(configFolder + `queue${sep}order.json`, this.queueOrder)
					}
				} else {
					let currentItem: any
					try {
						currentItem = JSON.parse(fs.readFileSync(configFolder + `queue${sep}${filename}`).toString())
					} catch {
						safeUnlink(configFolder + `queue${sep}${filename}`)
						return
					}
					if (!currentItem || typeof currentItem !== 'object' || Array.isArray(currentItem)) {
						safeUnlink(configFolder + `queue${sep}${filename}`)
						return
					}
					if (currentItem.status === 'inQueue') {
						let downloadObject: any
						switch (currentItem.__type__) {
							case 'Single':
								downloadObject = new Single(currentItem)
								if (downloadObject.single?.trackAPI_gw) {
									safeUnlink(configFolder + `queue${sep}${filename}`)
									return
								}
								break
							case 'Collection':
								downloadObject = new Collection(currentItem)
								if (downloadObject.collection?.tracks_gw) {
									safeUnlink(configFolder + `queue${sep}${filename}`)
									return
								}
								break
							case 'Convertable':
								downloadObject = new Convertable(currentItem)
								break
							default:
								safeUnlink(configFolder + `queue${sep}${filename}`)
								return
						}
						if (!downloadObject?.uuid) {
							safeUnlink(configFolder + `queue${sep}${filename}`)
							return
						}
						this.queue[downloadObject.uuid] = downloadObject.getEssentialDict()
						this.queue[downloadObject.uuid].status = 'inQueue'
					} else if (typeof currentItem.uuid === 'string' && currentItem.uuid) {
						this.queue[currentItem.uuid] = currentItem
					} else {
						safeUnlink(configFolder + `queue${sep}${filename}`)
					}
				}
			} catch (e: any) {
				logger.error(`Skipping unreadable queue file ${filename}: ${e?.message ?? e}`)
				safeUnlink(configFolder + `queue${sep}${filename}`)
			}
		})
	}
}
