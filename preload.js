const { contextBridge, ipcRenderer } = require('electron')

// Expose a minimal, channel-whitelisted bridge. The webui (submodule) uses
// window.api.send/receive with these exact channel names, so keep that shape;
// just validate argument types now.
const SEND_CHANNELS = ['openDownloadsFolder', 'selectDownloadFolder']
const RECEIVE_CHANNELS = ['downloadFolderSelected']

contextBridge.exposeInMainWorld('api', {
	send: (channel, data) => {
		if (!SEND_CHANNELS.includes(channel)) return
		if (channel === 'selectDownloadFolder' && typeof data !== 'string') return
		ipcRenderer.send(channel, data)
	},
	receive: (channel, func) => {
		if (!RECEIVE_CHANNELS.includes(channel) || typeof func !== 'function') return
		// Deliberately strip the event object (it includes `sender`).
		ipcRenderer.on(channel, (event, ...args) => func(...args))
	}
})
