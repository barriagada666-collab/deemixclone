import { ref, watch } from 'vue'

/**
 * @typedef	{string}	Theme
 */

const THEMES = {
	dark: 'dark',
	light: 'light',
	purple: 'purple'
}

const initialTheme = localStorage.getItem('selectedTheme') || document.documentElement.dataset.theme || THEMES.dark
const currentTheme = ref(initialTheme)

watch(currentTheme, (newTheme, oldTheme) => {
	// No operation needed
	if (oldTheme === newTheme) return

	localStorage.setItem('selectedTheme', newTheme)
	document.documentElement.dataset.theme = newTheme

	animateAllElements()
})

let themeTransitionHandler = null
let themeCleanupTimer = null

function animateAllElements() {
	// Animating everything to have a smoother theme switch
	const allElements = document.querySelectorAll('*')

	allElements.forEach(el => {
		el.classList.add('changing-theme')
	})

	const cleanup = () => {
		allElements.forEach(el => {
			el.classList.remove('changing-theme')
		})
		if (themeTransitionHandler) {
			document.documentElement.removeEventListener('transitionend', themeTransitionHandler)
			themeTransitionHandler = null
		}
		if (themeCleanupTimer) {
			clearTimeout(themeCleanupTimer)
			themeCleanupTimer = null
		}
	}

	// REPAIR: replace any previous handler/timer, and ALWAYS clean up via a
	// timeout fallback — if no transition fires on the root element, the
	// old code left .changing-theme (transition: all) stuck on everything.
	if (themeTransitionHandler) {
		document.documentElement.removeEventListener('transitionend', themeTransitionHandler)
	}
	if (themeCleanupTimer) clearTimeout(themeCleanupTimer)

	themeTransitionHandler = cleanup
	document.documentElement.addEventListener('transitionend', cleanup)
	themeCleanupTimer = setTimeout(cleanup, 700)
}

export const useTheme = () => ({
	THEMES,
	currentTheme
})
