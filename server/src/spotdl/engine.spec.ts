import { EventEmitter } from 'events'
import fs from 'fs'
import os from 'os'
import path from 'path'
import { SpotdlEngine } from './engine'
import { SpotdlToolsStatus } from './tools'

class FakeChild extends EventEmitter {
	stdout = new EventEmitter()
	stderr = new EventEmitter()
	kill = jest.fn()
}

const nativeTools = (): SpotdlToolsStatus => ({
	spotdl: { name: 'spotdl', path: null, version: null },
	ytdlp: { name: 'yt-dlp', path: '/bin/yt-dlp', version: '2026' },
	ffmpeg: { name: 'ffmpeg', path: '/bin/ffmpeg', version: '8' }
})

const spotdlTools = (): SpotdlToolsStatus => ({
	...nativeTools(),
	spotdl: { name: 'spotdl', path: '/bin/spotdl', version: '4' }
})

const waitFor = async (check: () => boolean, timeout = 3000) => {
	const start = Date.now()
	while (!check()) {
		if (Date.now() - start > timeout) throw new Error('timeout waiting for condition')
		await new Promise(resolve => setTimeout(resolve, 5))
	}
}

const makeDeemix = (sp: any, downloadLocation: string) =>
	({
		settings: { downloadLocation },
		plugins: { spotify: { enabled: true, sp } }
	}) as any

const playlistSp = (playlistName = 'Mix', trackCount = 2) => ({
	getPlaylist: jest.fn(async () => ({
		body: {
			name: playlistName,
			tracks: {
				items: Array.from({ length: trackCount }, (_, index) => ({
					track: { id: `t${index}`, name: `Song ${index}`, artists: [{ name: 'Artist' }] }
				})),
				next: null
			}
		}
	})),
	getPlaylistTracks: jest.fn()
})

describe('SpotdlEngine', () => {
	let tmpDir: string
	beforeEach(() => {
		tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'spotdl-test-'))
	})
	afterEach(() => {
		fs.rmSync(tmpDir, { recursive: true, force: true })
	})

	it('rejects links that are not Spotify collections', () => {
		const engine = new SpotdlEngine({
			deemix: makeDeemix({}, tmpDir),
			listener: { send: jest.fn() },
			tools: nativeTools,
			spawnFn: jest.fn() as any
		})

		expect(() => engine.enqueue({ url: 'https://example.com/track/x' })).toThrow(/no soportado/)
	})

	it('downloads natively with yt-dlp and reports progress', async () => {
		const child = new FakeChild()
		const spawnFn: jest.Mock = jest.fn(() => child as any)
		const listener = { send: jest.fn() }
		const sp = {
			getTrack: jest.fn(async () => ({
				body: { id: 't1', name: 'Song', artists: [{ name: 'Artist' }], album: { name: 'Album' } }
			}))
		}
		const engine = new SpotdlEngine({
			deemix: makeDeemix(sp, tmpDir),
			listener,
			tools: nativeTools,
			spawnFn: spawnFn as any
		})

		const job = engine.enqueue({ url: 'spotify:track:t1' })
		await waitFor(() => spawnFn.mock.calls.length === 1)

		const [command, args] = spawnFn.mock.calls[0]
		expect(command).toBe('/bin/yt-dlp')
		expect(args).toContain('ytsearch1:Artist Song audio')

		child.stdout.emit('data', Buffer.from('[download]  42.0% of 3MiB\n'))
		await waitFor(() => (engine.getJob(job.uuid)?.progress ?? 0) === 42)

		child.emit('close', 0)
		await waitFor(() => engine.getJob(job.uuid)?.status === 'finished')

		const finished = engine.getJob(job.uuid)!
		expect(finished.completed).toBe(1)
		expect(finished.failed).toBe(0)
		expect(listener.send).toHaveBeenCalledWith(
			'spotdlUpdate',
			expect.objectContaining({ uuid: job.uuid, status: 'downloading' })
		)
		expect(fs.existsSync(path.join(tmpDir, 'Spotify', 'Song'))).toBe(true)
	})

	it('delegates to spotdl when it is installed', async () => {
		const child = new FakeChild()
		const spawnFn: jest.Mock = jest.fn(() => child as any)
		const engine = new SpotdlEngine({
			deemix: makeDeemix(playlistSp(), tmpDir),
			listener: { send: jest.fn() },
			tools: spotdlTools,
			spawnFn: spawnFn as any
		})

		const job = engine.enqueue({ url: 'spotify:playlist:p1' })
		await waitFor(() => spawnFn.mock.calls.length === 1)

		const [command, args] = spawnFn.mock.calls[0]
		expect(command).toBe('/bin/spotdl')
		expect(args.slice(0, 2)).toEqual(['download', 'https://open.spotify.com/playlist/p1'])

		child.stdout.emit('data', Buffer.from('Found 2 songs in playlist\n'))
		child.stdout.emit('data', Buffer.from('Downloaded "Song 0"\nDownloaded "Song 1"\n'))
		child.emit('close', 0)

		await waitFor(() => engine.getJob(job.uuid)?.status === 'finished')
		const finished = engine.getJob(job.uuid)!
		expect(finished.engine).toBe('spotdl')
		expect(finished.total).toBe(2)
		expect(finished.completed).toBe(2)
	})

	it('cancels a running job by killing the child process', async () => {
		const child = new FakeChild()
		const spawnFn: jest.Mock = jest.fn(() => child as any)
		const engine = new SpotdlEngine({
			deemix: makeDeemix(playlistSp('Mix', 3), tmpDir),
			listener: { send: jest.fn() },
			tools: nativeTools,
			spawnFn: spawnFn as any
		})

		const job = engine.enqueue({ url: 'spotify:playlist:p1' })
		await waitFor(() => spawnFn.mock.calls.length === 1)

		expect(engine.cancel(job.uuid)).toBe(true)
		expect(child.kill).toHaveBeenCalledWith('SIGTERM')

		child.emit('close', 143)
		await waitFor(() => engine.getJob(job.uuid)?.status === 'cancelled')
	})

	it('reports an error when Spotify is not configured', async () => {
		const engine = new SpotdlEngine({
			deemix: { settings: { downloadLocation: tmpDir }, plugins: { spotify: { enabled: false, sp: null } } } as any,
			listener: { send: jest.fn() },
			tools: nativeTools,
			spawnFn: jest.fn() as any
		})

		const job = engine.enqueue({ url: 'spotify:track:t1' })
		await waitFor(() => engine.getJob(job.uuid)?.status === 'error')

		expect(engine.getJob(job.uuid)?.error).toMatch(/Spotify no está configurado/)
	})

	it('falls back to the other engine when the requested one is missing', () => {
		const engine = new SpotdlEngine({
			deemix: makeDeemix({}, tmpDir),
			listener: { send: jest.fn() },
			tools: nativeTools,
			spawnFn: jest.fn() as any
		})

		expect(engine.chooseEngine('spotdl')).toBe('native')
		expect(engine.chooseEngine('auto')).toBe('native')
	})
})
