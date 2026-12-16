#!/usr/bin/env node
/*
 * Descarga las herramientas portables en build/bin/<plataforma>/ para que los
 * instaladores sean self-contained: en tiempo de ejecución no hace falta
 * Homebrew, pip ni nada en el PATH.
 *
 * Versiones y SHA-256 fijados. Es idempotente: conserva lo ya descargado salvo
 * --force. En macOS une los ffmpeg de arm64 y x64 con lipo en un único binario
 * universal (el DMG de la app es universal).
 *
 * Uso: node scripts/fetch-tools.js [darwin] [win32] [--force]
 * Por defecto, en macOS: darwin win32; en Windows: win32; en Linux: ninguno.
 */
const fs = require('fs')
const os = require('os')
const path = require('path')
const https = require('https')
const zlib = require('zlib')
const crypto = require('crypto')
const { execFileSync } = require('child_process')

const YTDLP_VERSION = '2026.12.12'
const FFMPEG_TAG = 'b6.1.1'

const gh = (repo, tag, asset) => `https://github.com/${repo}/releases/download/${tag}/${asset}`
const ytdlp = asset => gh('yt-dlp/yt-dlp', YTDLP_VERSION, asset)
const ffmpegStatic = asset => gh('eugeneware/ffmpeg-static', FFMPEG_TAG, asset)

// Cada entrada: nombre final, URL, SHA-256 del archivo descargado y si viene
// comprimido con gzip. Los archivos que no son ejecutables no llevan modo.
const PLATFORMS = {
	darwin: {
		files: [
			{
				name: 'yt-dlp',
				url: ytdlp('yt-dlp_macos'),
				sha256: '1f5896e8d8f6a29c97ce1b9831923284cbe852d086a52b9d7286065e5bbed619',
				mode: 0o755,
				note: 'universal2 (x86_64 + arm64)'
			},
			{
				name: 'ffmpeg-LICENSE.txt',
				url: ffmpegStatic('darwin-arm64.LICENSE'),
				sha256: null
			}
		],
		// ffmpeg se genera uniendo los binarios estáticos de ambas arquitecturas.
		lipo: {
			output: 'ffmpeg',
			inputs: [
				{ url: ffmpegStatic('ffmpeg-darwin-arm64.gz'), sha256: '8923876afa8db5585022d7860ec7e589af192f441c56793971276d450ed3bbfa' },
				{ url: ffmpegStatic('ffmpeg-darwin-x64.gz'), sha256: '929b375c1182d956c51f7ac25e0b2b0411fb01f6f407aa15c9758efeb4242106' }
			]
		}
	},
	win32: {
		files: [
			{
				name: 'yt-dlp.exe',
				url: ytdlp('yt-dlp.exe'),
				sha256: '4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6',
				mode: 0o755
			},
			{
				name: 'ffmpeg.exe',
				url: ffmpegStatic('ffmpeg-win32-x64.gz'),
				sha256: '8883a3dffbd0a16cf4ef95206ea05283f78908dbfb118f73c83f4951dcc06d77',
				gzip: true,
				mode: 0o755
			},
			{
				name: 'ffmpeg-LICENSE.txt',
				url: ffmpegStatic('win32-x64.LICENSE'),
				sha256: null
			}
		]
	}
}

const root = path.resolve(__dirname, '..')
const binRoot = path.join(root, 'build', 'bin')

function download(url, redirects = 5) {
	return new Promise((resolve, reject) => {
		https
			.get(url, { headers: { 'user-agent': 'deemix-gui-fetch-tools' } }, res => {
				if (res.statusCode >= 300 && res.statusCode < 400 && res.headers.location) {
					res.resume()
					if (redirects <= 0) return reject(new Error(`Too many redirects for ${url}`))
					download(new URL(res.headers.location, url).toString(), redirects - 1).then(resolve, reject)
					return
				}
				if (res.statusCode !== 200) {
					res.resume()
					return reject(new Error(`HTTP ${res.statusCode} for ${url}`))
				}
				const chunks = []
				res.on('data', chunk => chunks.push(chunk))
				res.on('end', () => resolve(Buffer.concat(chunks)))
				res.on('error', reject)
			})
			.on('error', reject)
	})
}

async function fetchVerified(entry) {
	const body = await download(entry.url)
	if (entry.sha256) {
		const digest = crypto.createHash('sha256').update(body).digest('hex')
		if (digest !== entry.sha256) {
			throw new Error(`SHA-256 mismatch for ${entry.url}\n  expected ${entry.sha256}\n  got      ${digest}`)
		}
	}
	return entry.gzip ? zlib.gunzipSync(body) : body
}

async function fetchFile(entry, outDir, force) {
	const target = path.join(outDir, entry.name)
	if (fs.existsSync(target) && !force) {
		console.log(`  = ${path.relative(root, target)} (ya existe)`)
		return
	}
	console.log(`  + ${entry.name} <- ${entry.url}`)
	const body = await fetchVerified(entry)
	fs.writeFileSync(target, body, entry.mode ? { mode: entry.mode } : undefined)
	if (entry.mode) fs.chmodSync(target, entry.mode)
}

async function fetchLipo(spec, outDir, force) {
	const target = path.join(outDir, spec.output)
	if (fs.existsSync(target) && !force) {
		console.log(`  = ${path.relative(root, target)} (ya existe)`)
		return
	}
	if (process.platform !== 'darwin') {
		throw new Error(`lipo is only available on macOS (needed for ${spec.output})`)
	}
	const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'deemix-tools-'))
	try {
		const thin = []
		for (const [index, input] of spec.inputs.entries()) {
			console.log(`  + ${spec.output}[${index}] <- ${input.url}`)
			const body = await fetchVerified({ ...input, gzip: true })
			const file = path.join(tmp, `input-${index}`)
			fs.writeFileSync(file, body, { mode: 0o755 })
			try {
				execFileSync('codesign', ['--remove-signature', file], { stdio: 'ignore' })
			} catch {
				// unsigned builds: nothing to remove
			}
			thin.push(file)
		}
		execFileSync('lipo', ['-create', ...thin, '-output', target])
		fs.chmodSync(target, 0o755)
		execFileSync('codesign', ['--force', '-s', '-', target], { stdio: 'ignore' })
		console.log(`  + ${path.relative(root, target)} (universal)`)
	} finally {
		fs.rmSync(tmp, { recursive: true, force: true })
	}
}

async function fetchPlatform(name, force) {
	const spec = PLATFORMS[name]
	if (!spec) throw new Error(`Unknown platform: ${name} (use darwin or win32)`)
	const outDir = path.join(binRoot, name)
	fs.mkdirSync(outDir, { recursive: true })
	console.log(`== ${name} ==`)
	for (const entry of spec.files) await fetchFile(entry, outDir, force)
	if (spec.lipo) await fetchLipo(spec.lipo, outDir, force)
}

async function main() {
	const args = process.argv.slice(2)
	const force = args.includes('--force')
	let platforms = args.filter(arg => !arg.startsWith('--'))
	if (platforms.length === 0) {
		if (process.platform === 'darwin') platforms = ['darwin', 'win32']
		else if (process.platform === 'win32') platforms = ['win32']
		else platforms = []
	}
	if (platforms.length === 0) {
		console.log('Nada que descargar para esta plataforma (pasa darwin/win32 explícitamente).')
		return
	}
	for (const platform of platforms) await fetchPlatform(platform, force)
}

main().catch(error => {
	console.error(`fetch-tools: ${error.message}`)
	process.exit(1)
})
