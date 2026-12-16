import { execFileSync } from 'child_process'
import fs from 'fs'
import path from 'path'

export interface SpotdlTool {
	name: string
	path: string | null
	version: string | null
}

export interface SpotdlToolsStatus {
	spotdl: SpotdlTool
	ytdlp: SpotdlTool
	ffmpeg: SpotdlTool
}

type ToolKey = keyof SpotdlToolsStatus

const COMMAND_NAMES: Record<ToolKey, string> = {
	spotdl: 'spotdl',
	ytdlp: 'yt-dlp',
	ffmpeg: 'ffmpeg'
}

const ENV_OVERRIDES: Record<ToolKey, string> = {
	spotdl: 'SPOTDL_PATH',
	ytdlp: 'YTDLP_PATH',
	ffmpeg: 'FFMPEG_PATH'
}

const VERSION_ARGS: Record<ToolKey, string[]> = {
	spotdl: ['--version'],
	ytdlp: ['--version'],
	ffmpeg: ['-version']
}

const CACHE_MS = 60_000
let cache: { at: number; status: SpotdlToolsStatus } | null = null

const findInPath = (name: string, envPath: string): string | null => {
	const extensions = process.platform === 'win32' ? ['.exe', '.cmd', ''] : ['']
	for (const dir of envPath.split(path.delimiter)) {
		if (!dir) continue
		for (const extension of extensions) {
			const candidate = path.join(dir, name + extension)
			try {
				fs.accessSync(candidate, fs.constants.X_OK)
				return candidate
			} catch {
				// keep looking
			}
		}
	}
	return null
}

const resolveToolPath = (key: ToolKey, env: NodeJS.ProcessEnv): string | null => {
	const override = env[ENV_OVERRIDES[key]]
	if (override) {
		try {
			fs.accessSync(override, fs.constants.X_OK)
			return override
		} catch {
			return null
		}
	}
	// Tools shipped with the app (Electron sets DEEMIX_TOOLS_DIR to the
	// resources folder): these make the downloader work with no installs.
	if (env.DEEMIX_TOOLS_DIR) {
		const bundled = findInPath(COMMAND_NAMES[key], env.DEEMIX_TOOLS_DIR)
		if (bundled) return bundled
	}
	return findInPath(COMMAND_NAMES[key], env.PATH ?? env.Path ?? '')
}

const detectTool = (key: ToolKey, env: NodeJS.ProcessEnv): SpotdlTool => {
	const toolPath = resolveToolPath(key, env)
	let version: string | null = null
	if (toolPath) {
		try {
			const output = execFileSync(toolPath, VERSION_ARGS[key], { timeout: 5000, encoding: 'utf8' })
			version = String(output).split('\n')[0].trim() || null
		} catch {
			// The binary exists but did not answer --version: still usable.
		}
	}
	return { name: COMMAND_NAMES[key], path: toolPath, version }
}

/**
 * Detects the download engines. Bundled tools (DEEMIX_TOOLS_DIR, set by the
 * Electron wrapper) take precedence over PATH, and each tool can be forced
 * with SPOTDL_PATH / YTDLP_PATH / FFMPEG_PATH.
 */
export const getToolsStatus = (env: NodeJS.ProcessEnv = process.env, force = false): SpotdlToolsStatus => {
	if (!force && cache && Date.now() - cache.at < CACHE_MS) return cache.status
	const status: SpotdlToolsStatus = {
		spotdl: detectTool('spotdl', env),
		ytdlp: detectTool('ytdlp', env),
		ffmpeg: detectTool('ffmpeg', env)
	}
	cache = { at: Date.now(), status }
	return status
}
