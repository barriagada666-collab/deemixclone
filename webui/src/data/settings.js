import { fetchData } from '@/utils/api'

let settingsData = {}
let defaultSettingsData = {}
let spotifyCredentials = {}

export async function getSettingsData() {
	const data = await fetchData('getSettings')
	const { settings, defaultSettings, spotifySettings } = data
	settingsData = settings
	defaultSettingsData = defaultSettings
	spotifyCredentials = spotifySettings || {}

	return { settingsData, defaultSettingsData, spotifyCredentials }
}

/**
 * @returns	{number}
 */
export function getInitialPreviewVolume() {
	let volume = parseInt(localStorage.getItem('previewVolume'), 10)

	if (isNaN(volume)) {
		volume = 80 // Default
		localStorage.setItem('previewVolume', volume.toString())
	}

	// REPAIR: clamp corrupt stored values (assigning >1 to audio.volume throws).
	return Math.min(100, Math.max(0, volume))
}

/**
 * @returns	{boolean}
 */
export function checkInitialSlimDownloads() {
	return localStorage.getItem('slimDownloads') === 'true'
}

/**
 * @returns	{boolean}
 */
export function checkInitialSlimSidebar() {
	return localStorage.getItem('slimSidebar') === 'true'
}

/**
 * @returns	{boolean}
 */
export function checkInitialShowBitrateTags() {
	return localStorage.getItem('showBitrateTags') === 'true'
}

/**
 * @returns	{boolean}
 */
export function checkInitialShowSearchButton() {
	return localStorage.getItem('showSearchButton') === 'true'
}
