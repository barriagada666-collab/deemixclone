import { spawn, ChildProcess } from 'child_process'
import { randomUUID } from 'crypto'
import fs from 'fs'
import path from 'path'
import { DeemixApp } from '../app'
import { Listener } from '../types'
import { logger } from '../helpers/logger'
import { getToolsStatus, SpotdlToolsStatus } from './tools'
import { parseSpotifyUrl, resolveSpotifyTracks, SpotdlTrackMeta } from './spotify'

export type SpotdlEngineChoice = 'auto' | 'spotdl' | 'native'
export type SpotdlJobStatus = 'queued' | 'resolving' | 'downloading' | 'finished' | 'cancelled' | 'error'

export interface SpotdlJobSnapshot {
	uuid: string
	url: string
	title: string
	engine: 'spotdl' | 'native'
	status: SpotdlJobStatus
	total: number
	completed: number
	failed: number
	current: string | null
	progress: number
	error?: string
}

interface SpotdlJob extends SpotdlJobSnapshot {
	selected: string[]
	requestedEngine: SpotdlEngineChoice
	cancelRequested: boolean
}

export interface SpotdlEngineDeps {
	deemix: DeemixApp
	listener: Listener
	tools?: () => SpotdlToolsStatus
	spawnFn?: typeof spawn
}

const MAX_JOBS = 50

const sanitizeFilename = (name: string): string =>
	(name || 'Unknown')
		// eslint-disable-next-line no-control-regex
		.replace(/[\\/:*?"<>|\u0000-\u001f]/g, '_')
		.replace(/\s+/g, ' ')
		.trim()
		.slice(0, 180) || 'Unknown'

const isTerminal = (status: SpotdlJobStatus) => ['finished', 'cancelled', 'error'].includes(status)

export class SpotdlEngine {
	private deps: SpotdlEngineDeps
	private jobs = new Map<string, SpotdlJob>()
	private order: string[] = []
	private running = false
	private children = new Map<string, ChildProcess>()

	constructor(deps: SpotdlEngineDeps) {
		this.deps = deps
	}

	private get tools(): SpotdlToolsStatus {
		return this.deps.tools ? this.deps.tools() : getToolsStatus()
	}

	getStatus() {
		return {
			tools: this.tools,
			jobs: this.order.map(uuid => this.snapshot(this.jobs.get(uuid)!))
		}
	}

	getJob(uuid: string): SpotdlJobSnapshot | null {
		const job = this.jobs.get(uuid)
		return job ? this.snapshot(job) : null
	}

	/** Chooses the engine, falling back to the other one when possible. */
	chooseEngine(requested: SpotdlEngineChoice = 'auto'): 'spotdl' | 'native' {
		const tools = this.tools
		const hasSpotdl = !!tools.spotdl.path
		const hasNative = !!tools.ytdlp.path && !!tools.ffmpeg.path

		if (requested === 'spotdl') {
			if (hasSpotdl) return 'spotdl'
			if (hasNative) return 'native'
		} else if (requested === 'native') {
			if (hasNative) return 'native'
			if (hasSpotdl) return 'spotdl'
		} else {
			if (hasSpotdl) return 'spotdl'
			if (hasNative) return 'native'
		}

		throw Object.assign(
			new Error(
				'No hay motor disponible: instala spotdl, o yt-dlp y ffmpeg (también puedes indicar sus rutas con SPOTDL_PATH / YTDLP_PATH / FFMPEG_PATH)'
			),
			{ status: 503 }
		)
	}

	enqueue(input: { url: string; selected?: string[]; engine?: SpotdlEngineChoice }): SpotdlJobSnapshot {
		const parsed = parseSpotifyUrl(input.url)
		if (!parsed) throw Object.assign(new Error('Enlace de Spotify no soportado'), { status: 400 })

		const job: SpotdlJob = {
			uuid: randomUUID(),
			url: `https://open.spotify.com/${parsed.type}/${parsed.id}`,
			title: parsed.id,
			engine: this.chooseEngine(input.engine),
			status: 'queued',
			total: 0,
			completed: 0,
			failed: 0,
			current: null,
			progress: 0,
			selected: input.selected ?? [],
			requestedEngine: input.engine ?? 'auto',
			cancelRequested: false
		}

		this.jobs.set(job.uuid, job)
		this.order.push(job.uuid)
		this.trimJobs()
		this.emit(job)
		void this.processQueue()
		return this.snapshot(job)
	}

	cancel(uuid: string): boolean {
		const job = this.jobs.get(uuid)
		if (!job || isTerminal(job.status) || job.cancelRequested) return false
		job.cancelRequested = true
		const child = this.children.get(uuid)
		if (child) {
			child.kill('SIGTERM')
		} else {
			job.status = 'cancelled'
			this.emit(job)
		}
		return true
	}

	private snapshot(job: SpotdlJob): SpotdlJobSnapshot {
		const copy: any = { ...job }
		delete copy.selected
		delete copy.requestedEngine
		delete copy.cancelRequested
		return copy as SpotdlJobSnapshot
	}

	private emit(job: SpotdlJob) {
		this.deps.listener.send('spotdlUpdate', this.snapshot(job))
	}

	private trimJobs() {
		while (this.order.length > MAX_JOBS) {
			const uuid = this.order[0]
			const job = this.jobs.get(uuid)
			if (job && !isTerminal(job.status)) break
			this.order.shift()
			this.jobs.delete(uuid)
		}
	}

	private async processQueue(): Promise<void> {
		if (this.running) return
		this.running = true
		try {
			let next = this.nextQueued()
			while (next) {
				await this.runJob(next)
				next = this.nextQueued()
			}
		} finally {
			this.running = false
		}
	}

	private nextQueued(): SpotdlJob | null {
		for (const uuid of this.order) {
			const job = this.jobs.get(uuid)
			if (job && job.status === 'queued') return job
		}
		return null
	}

	private async runJob(job: SpotdlJob): Promise<void> {
		job.status = 'resolving'
		this.emit(job)
		try {
			const spotify = this.deps.deemix.plugins?.spotify
			if (!spotify?.enabled || !spotify.sp) {
				throw Object.assign(new Error('Spotify no está configurado: agrega client ID y client secret en Ajustes'), {
					status: 503
				})
			}
			const parsed = parseSpotifyUrl(job.url)
			if (!parsed) throw new Error('Enlace de Spotify no soportado')

			const collection = await resolveSpotifyTracks(spotify.sp, parsed, job.selected)
			job.title = collection.title
			job.url = collection.link
			job.total = collection.tracks.length
			if (job.total === 0) throw new Error('No se encontraron pistas en la colección de Spotify')
			if (job.cancelRequested) {
				job.status = 'cancelled'
				return
			}

			job.status = 'downloading'
			this.emit(job)
			if (job.engine === 'spotdl') await this.runSpotdl(job)
			else await this.runNative(job, collection.tracks)

			if (job.cancelRequested) job.status = 'cancelled'
			else if (job.failed > 0 && job.completed === 0) job.status = 'error'
			else job.status = 'finished'
			if (!job.error && job.failed > 0) job.error = `${job.failed} pista(s) fallaron`
		} catch (e: any) {
			job.status = 'error'
			job.error = e?.message ?? String(e)
		} finally {
			this.emit(job)
			this.children.delete(job.uuid)
		}
	}

	private outputDir(job: SpotdlJob): string {
		const base = this.deps.deemix.settings?.downloadLocation || process.cwd()
		return path.join(base, 'Spotify', sanitizeFilename(job.title))
	}

	private runNative(job: SpotdlJob, tracks: SpotdlTrackMeta[]): Promise<void> {
		return (async () => {
			const dir = this.outputDir(job)
			fs.mkdirSync(dir, { recursive: true })
			const ytdlp = this.tools.ytdlp.path as string

			for (const track of tracks) {
				if (job.cancelRequested) break
				job.current = `${track.artists.join(', ')} - ${track.name}`
				job.progress = 0
				this.emit(job)

				const filename = `${sanitizeFilename(track.artists[0] ?? 'Unknown')} - ${sanitizeFilename(track.name)}.%(ext)s`
				const query = `${track.artists[0] ?? ''} ${track.name} audio`.trim()
				const args = [
					'-x',
					'--audio-format',
					'mp3',
					'--audio-quality',
					'0',
					'--embed-thumbnail',
					'--add-metadata',
					'--no-playlist',
					'--no-warnings',
					'--newline',
					'-o',
					path.join(dir, filename),
					`ytsearch1:${query}`
				]

				const code = await this.runChild(job, ytdlp, args, line => {
					const match = /\[download\]\s+(\d+(?:\.\d+)?)%/.exec(line)
					if (match) {
						job.progress = Math.min(100, Math.round(Number(match[1])))
						this.emit(job)
					}
				})

				if (job.cancelRequested) break
				if (code === 0) job.completed++
				else job.failed++
				job.progress = 0
				this.emit(job)
			}
		})()
	}

	private runSpotdl(job: SpotdlJob): Promise<void> {
		return (async () => {
			const dir = this.outputDir(job)
			fs.mkdirSync(dir, { recursive: true })
			const tools = this.tools
			job.current = job.title
			job.progress = 0
			this.emit(job)

			const args = [
				'download',
				job.url,
				'--output',
				path.join(dir, '{artist} - {title}.{output-ext}'),
				'--format',
				'mp3'
			]
			if (tools.ffmpeg.path) args.push('--ffmpeg', tools.ffmpeg.path)

			const code = await this.runChild(job, tools.spotdl.path as string, args, line => {
				const found = /Found (\d+) songs/.exec(line)
				if (found) {
					job.total = Number(found[1])
					this.emit(job)
				}
				const downloaded = /Downloaded "(.*)"/.exec(line)
				if (downloaded) {
					job.completed++
					job.current = downloaded[1]
					job.progress = job.total ? Math.min(100, Math.round((job.completed / job.total) * 100)) : job.progress
					this.emit(job)
				}
			})

			if (!job.cancelRequested && code !== 0 && job.completed === 0) {
				job.failed++
				job.error = `spotdl terminó con código ${code}`
			}
		})()
	}

	private runChild(job: SpotdlJob, command: string, args: string[], onLine: (line: string) => void): Promise<number> {
		return new Promise(resolve => {
			let child: ChildProcess
			try {
				const spawnFn = this.deps.spawnFn ?? spawn
				child = spawnFn(command, args, { windowsHide: true })
			} catch (e: any) {
				logger.error(`Could not start ${command}: ${e?.message ?? e}`)
				resolve(-1)
				return
			}
			this.children.set(job.uuid, child)

			let buffer = ''
			const handleData = (chunk: Buffer) => {
				buffer += chunk.toString()
				let index = buffer.indexOf('\n')
				while (index !== -1) {
					const line = buffer.slice(0, index).trim()
					buffer = buffer.slice(index + 1)
					if (line) onLine(line)
					index = buffer.indexOf('\n')
				}
			}
			child.stdout?.on('data', handleData)
			child.stderr?.on('data', handleData)
			child.on('error', (error: Error) => {
				logger.error(`${command} failed: ${error.message}`)
				this.children.delete(job.uuid)
				resolve(-1)
			})
			child.on('close', (code: number | null) => {
				if (buffer.trim()) onLine(buffer.trim())
				this.children.delete(job.uuid)
				resolve(code ?? -1)
			})
		})
	}
}
