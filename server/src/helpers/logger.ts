import fs from 'fs'
import { join as joinPath } from 'path'
import os from 'os'
import { createLogger, format, transports } from 'winston'
// @ts-expect-error
import deemix from 'deemix'
const { combine, timestamp, errors, colorize, printf } = format

const logFolder: string = joinPath(deemix.utils.localpaths.getConfigFolder(), 'logs')

// Replaces the (ESM-only) `dateformat` dependency with native formatting,
// keeping the historical `yyyy-mm-dd-HH.MM.ss` log filename shape.
function logTimestamp(d = new Date()): string {
	const p = (n: number) => String(n).padStart(2, '0')
	return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}-${p(d.getHours())}.${p(d.getMinutes())}.${p(d.getSeconds())}`
}
const logFilename = joinPath(logFolder, `${logTimestamp()}.log`)

const logFormat = printf(error => {
	const { level, message, timestamp, stack } = error
	let result = `${timestamp} [${level}] ${message}`
	if (stack && !String(message).startsWith('uncaughtException')) result += '\n' + stack + '\n'
	return result
})

export const logger = createLogger({
	// REPAIR: never kill the (Electron main) process on an uncaught error or
	// unhandled rejection — log it and let the app keep running.
	exitOnError: false,
	format: combine(errors({ stack: true }), timestamp(), logFormat),
	transports: [
		new transports.File({
			handleExceptions: true,
			handleRejections: true,
			format: combine(errors({ stack: true }), timestamp(), logFormat),
			filename: logFilename
		}),
		new transports.Console({
			handleExceptions: true,
			handleRejections: true,
			format: combine(errors({ stack: true }), colorize(), timestamp(), logFormat)
		})
	]
})

export function removeOldLogs(logFilesNumber: number) {
	try {
		fs.mkdirSync(logFolder, { recursive: true })
		fs.appendFileSync(logFilename, `${os.platform()} - ${os.type()} ${os.release()} ${os.arch()}\n\n`)
		const files = fs
			.readdirSync(logFolder, { withFileTypes: true })
			.filter(entry => entry.isFile() && entry.name.endsWith('.log'))
			.map(entry => entry.name)
		const logs = files.map(file => file.substring(0, file.length - 4)).sort()
		if (logs.length > logFilesNumber) {
			for (let i = 0; i < logs.length - logFilesNumber; i++) {
				fs.rmSync(joinPath(logFolder, logs[i] + '.log'), { force: true })
			}
		}
	} catch (e: any) {
		// REPAIR: log cleanup must never abort server startup.
		console.error(`removeOldLogs failed: ${e?.message ?? e}`)
	}
}
