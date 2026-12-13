import { createApp } from 'vue'

import '@/styles/vendor/material-icons.css'
import '@/styles/vendor/OpenSans.css'

import '@/styles/css/tailwind.css'

import '@/styles/css/normalize.css'
import '@/styles/css/base.css'
import '@/styles/css/components.css'
import '@/styles/css/helpers.css'
import '@/styles/css/icons.css'
import '@/styles/css/tables.css'
import '@/styles/css/typography.css'

import App from '@/App.vue'
import i18n from '@/plugins/i18n'
import router from '@/router'
import store from '@/store'

import { socket } from '@/utils/socket'
import EventBus from '@/utils/EventBus'
import { fetchData, postToServer } from '@/utils/api'
import { toast } from '@/utils/toasts'
import { isValidURL } from '@/utils/utils'
import { sendAddToQueue } from '@/utils/downloads'
import { SPOTIFY_STATUS } from '@/constants'

/* ===== Random utils ===== */

/* eslint-disable no-extend-native */
String.prototype.capitalize = function () {
	return this.charAt(0).toUpperCase() + this.slice(1)
}
// Reset if ejs fails
if (location.base == "<%= locationBase %>") location.base = "/"

/* ===== App initialization ===== */
async function startApp() {
	document.getElementById('missingBundle')?.remove()
	createApp(App).use(store).use(router).use(i18n).mount('#app')

	const connectResponse = await fetchData('connect')
	const spotifyStatus = connectResponse.spotifyEnabled ? SPOTIFY_STATUS.ENABLED : SPOTIFY_STATUS.DISABLED

	if (connectResponse.deezerAvailable === 'no-network') {
		document.getElementById('deezer_not_reachable')?.classList.remove('hide')
	}
	if (connectResponse.deezerAvailable === 'no') {
		document.getElementById('deezer_not_available')?.classList.remove('hide')
	}

	store.dispatch('setAppInfo', connectResponse.update).catch(console.error)
	store.dispatch('setSpotifyStatus', spotifyStatus).catch(console.error)

	let arl = localStorage.getItem('arl')
	let accessToken = localStorage.getItem('accessToken')

	if (connectResponse.singleUser) {
		if (connectResponse.singleUser.arl) arl = connectResponse.singleUser.arl
		if (connectResponse.singleUser.accessToken) accessToken = connectResponse.singleUser.accessToken
	}

	if (connectResponse.autologin) {
		console.info('Autologin')
		const accountNum = localStorage.getItem('accountNum')

		async function login(arl, accountNum) {
			toast(i18n.global.t('toasts.loggingIn'), 'loading', false, 'login-toast')
			arl = arl.trim()
			const child = parseInt(accountNum, 10) || 0

			try {
				if (child !== 0) {
					return await postToServer('loginArl', { arl, force: true, child })
				}
				return await postToServer('loginArl', { arl })
			} catch (error) {
				// REPAIR: postToServer now rejects on failure; a failed
				// autologin must surface as login-failed, not crash startApp.
				console.error('Autologin failed:', error)
				return { status: 0 }
			}
		}

		if (arl) {
			let result = await login(arl, accountNum)
			if (result?.status === 0 && accessToken) {
				try {
					const { arl: newArl } = await postToServer('loginWithCredentials', { accessToken })
					if (newArl && newArl !== arl) {
						arl = newArl
						store.dispatch('setARL', { arl })
					}
					result = await login(newArl, accountNum)
				} catch (error) {
					console.error('Login with stored access token failed:', error)
				}
			}
			loggedIn(result || { status: 0 })
		}
	} else {
		loggedIn({ status: 3, user: connectResponse.currentUser, arl })
	}

	if (connectResponse.checkForUpdates) {
		toast(i18n.global.t('toasts.checkingUpdates'), 'loading', false, 'updates-toast')
		try {
			const updates = await fetchData('checkForUpdates')
			await store.dispatch('setUpdateInfo', updates).catch(console.error)
			if (updates.updateAvailable) {
				toast(i18n.global.t('toasts.updateAvailable'), 'browser_updated', true, 'updates-toast')
			} else {
				toast(i18n.global.t('toasts.noUpdateAvailable'), 'done', true, 'updates-toast')
			}
		} catch (error) {
			// REPAIR: always dismiss the loading toast, even on failure.
			console.error(error)
			toast(i18n.global.t('toasts.noUpdateAvailable'), 'error', true, 'updates-toast')
		}
	}
}

function initClient() {
	store.dispatch('setClientMode', true)
	setClientModeKeyBindings()
}

document.addEventListener('DOMContentLoaded', startApp)
if (window.api) {
	initClient()
}

/* ===== Global shortcuts ===== */

document.addEventListener('paste', async pasteEvent => {
	if (pasteEvent.target.localName === 'input') return

	let pastedText = pasteEvent.clipboardData?.getData('Text') || ''

	if (isValidURL(pastedText)) {
		if (router.currentRoute.name === 'Link Analyzer') {
			// REPAIR: this used socket.emit('analyzeLink'), but the server
			// has no such websocket module — pasting in the Analyzer did
			// nothing. Use the same HTTP flow as the search bar.
			EventBus.$emit('analyze_loading')
			try {
				const analyzedData = await fetchData('analyzeLink', { term: pastedText.trim() })
				if (analyzedData.errorCode) {
					if (analyzedData.errorCode === 'AL03') EventBus.$emit('analyze_error', analyzedData)
					else EventBus.$emit('analyze_notSupported', analyzedData)
				} else if (analyzedData.type === 'track') {
					EventBus.$emit('analyze_track', analyzedData)
				} else if (analyzedData.type === 'album') {
					EventBus.$emit('analyze_album', analyzedData)
				} else {
					EventBus.$emit('analyze_notSupported', analyzedData)
				}
			} catch (error) {
				console.error(error)
				EventBus.$emit('analyze_error', { errorMessage: error?.message })
			}
		} else {
			if (pastedText.includes('\n')) pastedText = pastedText.replace(/\n/g, ';')
			sendAddToQueue(pastedText)
		}
	} else {
		const searchbar = document.querySelector('#searchbar')
		if (searchbar) {
			searchbar.select()
			searchbar.setSelectionRange(0, 99999)
		}
	}
})

/**
 * Sets up key bindings that already work in the browser (server mode)
 */
function setClientModeKeyBindings() {
	document.addEventListener('keyup', keyEvent => {
		// ALT + left
		if (keyEvent.altKey && keyEvent.key === 'ArrowLeft') {
			router.back()
		}

		// ALT + right
		if (keyEvent.altKey && keyEvent.key === 'ArrowRight') {
			router.forward()
		}
	})
}
function loggedIn(data) {
	const { status, user } = data

	switch (status) {
		case 1:
		case 3:
			// Login ok
			toast(i18n.global.t('toasts.loggedIn'), 'done', true, 'login-toast')

			store.dispatch('login', data)
			break
		case 2:
			// Already logged in
			toast(i18n.global.t('toasts.alreadyLogged'), 'done', true, 'login-toast')

			store.dispatch('setUser', user)
			break
		case 0:
			// Login failed
			toast(i18n.global.t('toasts.loginFailed'), 'close', true, 'login-toast')

			store.dispatch('removeARL')
			break
		case -1:
			toast(i18n.global.t('toasts.deezerNotAvailable'), 'close', true, 'login-toast')

		// TODO
		// $('#open_login_prompt').show()
		// document.getElementById('logged_in_info').classList.add('hide')
		// $('#settings_username').text('Not Logged')
		// $('#settings_picture').attr('src', `https://e-cdns-images.dzcdn.net/images/user/125x125-000000-80-0-0.jpg`)
		// document.getElementById('home_not_logged_in').classList.remove('hide')
	}
}

/* ===== Socketio listeners ===== */

// REPAIR: dead socket.io-era listeners (message/restoringQueue/errorMessage/
// converting/toast) removed — nothing in the server emits those keys.

socket.on('cancellingCurrentItem', function (uuid) {
	toast(i18n.global.t('toasts.cancellingCurrentItem'), 'loading', false, 'cancelling_' + uuid)
})

socket.on('currentItemCancelled', function (uuid) {
	toast(i18n.global.t('toasts.currentItemCancelled'), 'done', true, 'cancelling_' + uuid)
})

socket.on('startAddingArtist', function (data) {
	if (!data) return
	toast(i18n.global.t('toasts.startAddingArtist', { artist: data.name }), 'loading', false, 'artist_' + data.id)
})

socket.on('finishAddingArtist', function (data) {
	if (!data) return
	toast(i18n.global.t('toasts.finishAddingArtist', { artist: data.name }), 'done', true, 'artist_' + data.id)
})

socket.on('queueError', function (queueItem) {
	if (!queueItem) return
	const label = queueItem.link || i18n.global.t('globals.empty') || 'Error'
	if (queueItem.errid) {
		toast(label + ' - ' + i18n.global.t(`errors.ids.${queueItem.errid}`), 'error')
	} else {
		toast(label + ' - ' + (queueItem.error || 'Unknown error'), 'error')
	}
})

socket.on('alreadyInQueue', function (data) {
	if (!data) return
	toast(i18n.global.t('toasts.alreadyInQueue', { item: data.title }), 'playlist_add_check')
})

socket.on('queueErrorNotLoggedIn', function () {
	toast(i18n.global.t('toasts.loginNeededToDownload'), 'report')
})
const bitrateLabels = {
	15: '360 HQ',
	14: '360 MQ',
	13: '360 LQ',
	9: 'FLAC',
	3: '320kbps',
	1: '128kbps',
	8: '128kbps',
	0: 'MP3'
}
socket.on('queueErrorCantStream', function (bitrate) {
	toast(i18n.global.t('toasts.queueErrorCantStream', {bitrate: bitrateLabels[bitrate]}), 'report')
})

socket.on('startGeneratingItems', function (data) {
	if (!data) return
	toast(i18n.global.t('toasts.startGeneratingItems', { n: data.total }), 'loading', false, 'batch_' + data.uuid)
})

socket.on('finishGeneratingItems', function (data) {
	if (!data) return
	toast(i18n.global.t('toasts.finishGeneratingItems', { n: data.total }), 'done', true, 'batch_' + data.uuid)
})
window.addEventListener('deemix:toast', event => {
	const { msg, icon } = event.detail || {}
	if (msg) toast(msg, icon || 'error')
})

