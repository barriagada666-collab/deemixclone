const { app, BrowserWindow, ipcMain, shell, dialog, Menu, MenuItem } = require('electron')
// electron-context-menu v4 is ESM: require() yields a namespace object
// whose callable is the default export (v3 exported the function directly).
const contextMenuModule = require('electron-context-menu')
const contextMenu = contextMenuModule.default || contextMenuModule
const WindowStateManager = require('electron-window-state-manager')
const path = require('path')
const os = require('os')
const yargs = require('yargs/yargs')
const { hideBin } = require('yargs/helpers')
const argv = yargs(hideBin(process.argv)).options({
	port: { type: 'string', default: '6595' },
	host: { type: 'string', default: '127.0.0.1' },
	dev: { type: 'boolean', default: false }
}).argv

// Download tools bundled with the app: build/bin/<platform> in development,
// Contents/Resources/bin when packaged. The server prefers them over PATH so
// downloads work with nothing installed.
process.env.DEEMIX_TOOLS_DIR = app.isPackaged
	? path.join(process.resourcesPath, 'bin')
	: path.join(__dirname, 'build', 'bin', process.platform === 'darwin' ? 'darwin' : process.platform === 'win32' ? 'win32' : 'linux')

const { DeemixServer } = require('./server/dist/app.js')
const fs = require('fs')

// Centralized crash capture for the GUI process (dev and packaged builds).
function appendCrashLog(kind, error) {
	try {
		const logsDir = path.join(app.getPath('userData'), 'logs')
		fs.mkdirSync(logsDir, { recursive: true })
		const file = path.join(logsDir, `crash-${new Date().toISOString().slice(0, 10)}.log`)
		const detail = error && error.stack ? error.stack : String(error)
		fs.appendFileSync(file, `[${new Date().toISOString()}] ${kind}: ${detail}\n`)
	} catch {
		// Logging must never mask the original error.
	}
	console.error(kind, error)
}
process.on('uncaughtException', error => appendCrashLog('uncaughtException', error))
process.on('unhandledRejection', error => appendCrashLog('unhandledRejection', error))

// Single-instance lock: a second launch focuses the existing window instead
// of fighting over the port/queue files (the old code only had a comment).
const gotLock = app.requestSingleInstanceLock()
if (!gotLock) {
	app.quit()
	process.exit(0)
}

function normalizePortInput(value) {
	const port = Number.parseInt(value, 10)
	return Number.isInteger(port) && port >= 1 && port <= 65535 ? String(port) : '6595'
}

const PORT = normalizePortInput(process.env.DEEMIX_SERVER_PORT || argv.port)
process.env.DEEMIX_SERVER_PORT = PORT
process.env.DEEMIX_HOST = argv.host

const server = new DeemixServer(argv.host, PORT, '/', false)
server.init()

const SERVER_ORIGIN = `http://${argv.host}:${PORT}`

function isSafeExternalUrl(rawUrl) {
	try {
		const url = new URL(rawUrl)
		// Only http(s): never hand file:, smb:, or custom-scheme URLs to the OS.
		return url.protocol === 'http:' || url.protocol === 'https:'
	} catch {
		return false
	}
}

// Origin comparison, not a string prefix: "http://127.0.0.1:6595.evil.com"
// starts with the server origin but is a different site.
function isServerUrl(rawUrl) {
	try {
		return new URL(rawUrl).origin === new URL(SERVER_ORIGIN).origin
	} catch {
		return false
	}
}

let win = null
const windowState = new WindowStateManager('mainWindow', {
	defaultWidth: 1100,
	defaultHeight: 800
})

function createWindow() {
	win = new BrowserWindow({
		width: windowState.width,
		height: windowState.height,
		// REPAIR (responsive): below this the three-column layout
		// (sidebar + content + download bar) cannot fit usable content.
		minWidth: 760,
		minHeight: 500,
		x: windowState.x,
		y: windowState.y,
		useContentSize: true,
		autoHideMenuBar: true,
		icon: path.join(__dirname, os.platform() === 'win32' ? 'build/icon.ico' : 'build/64x64.png'),
		webPreferences: {
			preload: path.join(__dirname, 'preload.js'),
			// Explicit hardening (were implicit defaults in Electron 22):
			contextIsolation: true,
			nodeIntegration: false,
			sandbox: true,
			webSecurity: true
		}
	})

	win.setMenu(null)

	if (argv.dev) {
		const menu = new Menu()
		menu.append(
			new MenuItem({
				label: 'DevTools',
				submenu: [
					{ role: 'reload', accelerator: 'f5', click: () => win.reload() },
					{ role: 'devtools', accelerator: 'f12', click: () => win.webContents.toggleDevTools() }
				]
			})
		)
		Menu.setApplicationMenu(menu)
	}

	// Modern replacement for the removed 'new-window' event: deny new windows,
	// hand validated http(s) links to the user's browser.
	win.webContents.setWindowOpenHandler(({ url }) => {
		if (isSafeExternalUrl(url)) shell.openExternal(url)
		return { action: 'deny' }
	})

	// The renderer must never navigate away from the local deemix server
	// (top-level navigation to arbitrary sites / local files is blocked;
	// SPA route changes are same-origin and unaffected).
	win.webContents.on('will-navigate', (event, url) => {
		if (!isServerUrl(url)) {
			event.preventDefault()
			if (isSafeExternalUrl(url)) shell.openExternal(url)
		}
	})

	win.loadURL(SERVER_ORIGIN)

	if (windowState.maximized) {
		win.maximize()
	}

	win.on('close', () => {
		try {
			windowState.saveState(win)
			if (server.deemixApp.getSettings().settings.clearQueueOnExit) {
				server.deemixApp.cancelAllDownloads()
			}
		} catch (error) {
			// Never block quit on a settings/queue error while closing.
			console.error('Error during window close:', error)
		}
	})
}

app.on('second-instance', () => {
	if (win) {
		if (win.isMinimized()) win.restore()
		win.focus()
	}
})

app.whenReady().then(() => {
	createWindow()
	try {
		contextMenu({
			showLookUpSelection: false,
			showSearchWithGoogle: false,
			showInspectElement: !!argv.dev
		})
	} catch (error) {
		// A broken context menu must never take the whole app down.
		console.error('Failed to install context menu:', error)
	}

	app.on('activate', () => {
		if (BrowserWindow.getAllWindows().length === 0) {
			createWindow()
		}
	})
})

app.on('window-all-closed', async () => {
	if (process.platform !== 'darwin') {
		await server.close().catch(() => {})
		app.quit()
	}
})

ipcMain.on('openDownloadsFolder', event => {
	if (!win || event.sender !== win.webContents) return
	const { downloadLocation } = server.deemixApp.getSettings().settings
	if (typeof downloadLocation === 'string' && downloadLocation) {
		shell.openPath(downloadLocation).catch(() => {})
	}
})

ipcMain.on('selectDownloadFolder', async (event, downloadLocation) => {
	if (!win || event.sender !== win.webContents) return
	const result = await dialog.showOpenDialog(win, {
		defaultPath: typeof downloadLocation === 'string' && downloadLocation ? downloadLocation : undefined,
		properties: ['openDirectory', 'createDirectory']
	})
	// `path` here used to shadow the imported path module (`let path = ...`).
	if (result.filePaths[0]) win.webContents.send('downloadFolderSelected', result.filePaths[0])
})
