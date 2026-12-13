<template>
  <div
    v-show="menuOpen"
    ref="contextMenu"
    class="context-menu"
    :style="{ top: yPos, left: xPos }"
  >
    <button
      v-for="option of sortedOptions"
      v-show="option.show"
      :key="option.label"
      class="btn menu-option"
      @click.prevent="option.action"
    >
      <span class="menu-option__text">{{ option.label }}</span>
    </button>
  </div>
</template>

<script>
import { sendAddToQueue } from '@/utils/downloads'
import EventBus from '@/utils/EventBus'
import { generatePath, copyToClipboard } from '@/utils/utils'
import { downloadQualities } from '@/data/qualities'
import { toast } from '@/utils/toasts'

export default {
	data() {
		return {
			menuOpen: false,
			xPos: 0,
			yPos: 0,
			deezerHref: '',
			generalHref: '',
			imgSrc: ''
		}
	},
	computed: {
		options() {
			// In the action property:
			// Use arrow functions to keep the Vue instance in 'this'
			// Use normal functions to keep the object instance in 'this'
			const options = {
				copyLink: {
					label: this.$t('globals.copyLink'),
					show: false,
					position: 3,
					action: async () => {
						const ok = await copyToClipboard(this.generalHref)
						if (!ok) toast(this.$t('globals.copyFailed'), 'error')
					}
				},
				copyImageLink: {
					label: this.$t('globals.copyImageLink'),
					show: false,
					position: 4,
					action: async () => {
						const ok = await copyToClipboard(this.imgSrc)
						if (!ok) toast(this.$t('globals.copyFailed'), 'error')
					}
				},
				copyDeezerLink: {
					label: this.$t('globals.copyDeezerLink'),
					show: false,
					position: 5,
					action: async () => {
						const ok = await copyToClipboard(this.deezerHref)
						if (!ok) toast(this.$t('globals.copyFailed'), 'error')
					}
				}
				// REPAIR: dead cut/copy/paste options removed — showMenu never
				// enabled them, and they relied on deprecated/blocked
				// execCommand('paste') without any error handling.
			}

			const nextValuePosition = Object.values(options).length + 1

			downloadQualities.forEach((quality, index) => {
				options[quality.objName] = {
					label: `${this.$t('globals.download', { thing: quality.label })}`,
					show: false,
					position: nextValuePosition + index,
					action: sendAddToQueue.bind(null, this.deezerHref, quality.value)
				}
			})

			return options
		},
		/**
		 * This computed property is used for rendering the options in the wanted order
		 * while keeping the options computed property an Object to make the properties
		 * accessible via property name (es this.options.copyLink)
		 *
		 * @return	{object[]}	Options in order according to position property
		 */
		sortedOptions() {
			return Object.values(this.options).sort((first, second) => {
				return first.position < second.position ? -1 : 1
			})
		}
	},
	mounted() {
		EventBus.$on('ContextMenu:searchbar', this.showSearchbarMenu)
		document.body.addEventListener('contextmenu', this.showMenu)
		document.body.addEventListener('click', this.hideMenu)
		document.addEventListener('keydown', this.onKeydown)
		window.addEventListener('resize', this.onViewportChange)
		window.addEventListener('scroll', this.onViewportChange, true)
	},
	beforeUnmount() {
		// REPAIR: all global listeners are removed (previously leaked).
		EventBus.$off('ContextMenu:searchbar', this.showSearchbarMenu)
		document.body.removeEventListener('contextmenu', this.showMenu)
		document.body.removeEventListener('click', this.hideMenu)
		document.removeEventListener('keydown', this.onKeydown)
		window.removeEventListener('resize', this.onViewportChange)
		window.removeEventListener('scroll', this.onViewportChange, true)
	},
	methods: {
		showSearchbarMenu(url) {
			const searchbar = document.getElementById('searchbar')
			if (!searchbar) return
			searchbar.dataset.cmLink = url
			const rect = searchbar.getBoundingClientRect()
			const contextMenuEvent = {
				pageX: rect.left + window.scrollX,
				pageY: rect.bottom + window.scrollY,
				target: searchbar,
				dummy: true
			}
			this.showMenu(contextMenuEvent)
			delete searchbar.dataset.cmLink
		},
		showMenu(contextMenuEvent) {
			const { pageX, pageY, target: elementClicked } = contextMenuEvent
			const path = generatePath(elementClicked)
			let deezerLink = null
			let isLinkOnly = false

			// Searching for the first element with a data-link attribute
			// let deezerLink = this.searchForDataLink(...)
			for (let i = 0; i < path.length; i++) {
				if (path[i] == document) break

				if (path[i].matches('[data-link]')) {
					deezerLink = path[i].dataset.link
					break
				}

				if (path[i].matches('[data-cm-link]')) {
					deezerLink = path[i].dataset.cmLink
					break
				}

				if (path[i].matches('[data-link-only]')) {
					deezerLink = path[i].dataset.linkOnly
					isLinkOnly = true
					break
				}
			}

			const isLink = elementClicked.matches('a')
			const isImage = elementClicked.matches('img')
			const isSearchbar = elementClicked.matches('input#searchbar')
			const hasDeezerLink = !!deezerLink

			if (!isLink && !isImage && !hasDeezerLink) {
				// REPAIR: a second right-click elsewhere closes the previously
				// opened custom menu instead of leaving both menus competing.
				if (this.menuOpen) this.hideMenuNow()
				return
			}

			if (!contextMenuEvent.dummy) contextMenuEvent.preventDefault()
			this.menuOpen = true
			this.positionMenu(pageX, pageY)
			this.$nextTick(() => {
				const firstButton = this.$refs.contextMenu?.querySelector('button')
				firstButton?.focus()
			})

			if (isLink) {
				// Show 'Copy Link' option
				this.generalHref = elementClicked.href
				this.options.copyLink.show = true
			}

			if (isImage) {
				// Show 'Copy Image Link' option
				this.imgSrc = elementClicked.src
				this.options.copyImageLink.show = true
			}

			if (deezerLink) {
				// Show 'Copy Deezer Link' option
				this.deezerHref = deezerLink
				this.showDeezerOptions(isSearchbar, isLinkOnly)
			}
		},
		onKeydown(event) {
			if (this.menuOpen && event.key === 'Escape') this.hideMenuNow()
		},
		onViewportChange() {
			if (this.menuOpen) this.hideMenuNow()
		},
		hideMenuNow() {
			this.menuOpen = false
			this.options.copyLink.show = false
			this.options.copyDeezerLink.show = false
			this.options.copyImageLink.show = false
			downloadQualities.forEach(quality => {
				if (this.options[quality.objName]) this.options[quality.objName].show = false
			})
		},
		hideMenu() {
			if (!this.menuOpen) return

			// Finish all operations before closing (may be not necessary)
			this.$nextTick()
				.then(() => {
					this.menuOpen = false

					this.options.copyLink.show = false
					this.options.copyDeezerLink.show = false
					this.options.copyImageLink.show = false

					downloadQualities.forEach(quality => {
						this.options[quality.objName].show = false
					})
				})
				.catch(err => {
					console.error(err)
				})
		},
		positionMenu(newX, newY) {
			this.xPos = `${newX}px`
			this.yPos = `${newY}px`

			this.$nextTick().then(() => {
				// REPAIR: newX/newY are PAGE coordinates (pageX/pageY) while
				// innerWidth/innerHeight are VIEWPORT sizes — compensate scroll.
				const { innerHeight, innerWidth, scrollX, scrollY } = window
				const rect = this.$refs.contextMenu.getBoundingClientRect()
				const menuXOffest = newX + rect.width
				const menuYOffest = newY + rect.height

				if (menuXOffest > innerWidth + scrollX) {
					const difference = menuXOffest - (innerWidth + scrollX) + 15
					this.xPos = `${Math.max(scrollX, newX - difference)}px`
				}

				if (menuYOffest > innerHeight + scrollY) {
					const difference = menuYOffest - (innerHeight + scrollY) + 15
					this.yPos = `${Math.max(scrollY, newY - difference)}px`
				}
			})
		},
		showDeezerOptions(isSearchbar, isLinkOnly) {
			if (!isSearchbar) this.options.copyDeezerLink.show = true

			if (!isLinkOnly) downloadQualities.forEach(quality => {
				this.options[quality.objName].show = true
			})
		}
	}
}
</script>

<style scoped>
.context-menu {
	position: absolute;
	top: 0;
	left: 0;
	min-width: 100px;
	border-radius: 7px;
	background: var(--secondary-background);
	box-shadow: 4px 10px 18px 0px hsla(0, 0%, 0%, 0.15);
	overflow: hidden;
	z-index: 10000;
}

.menu-option {
	display: flex;
	align-items: center;
	width: 100%;
	height: 40px;
	padding-left: 10px;
	padding-right: 10px;
	color: var(--foreground);
	cursor: pointer;
}
.menu-option:hover {
	background: var(--table-highlight);
	filter: brightness(150%);
}
.menu-option__text {
	text-transform: capitalize;
}

/* Resetting buttons only for this component (because the style is scoped) */
button {
	color: var(--primary-text);
	color: unset;
	background-color: var(--primary-color);
	background-color: unset;
	min-width: unset;
	position: unset;
	border: unset;
	border-radius: unset;
	font-family: unset;
	font-weight: unset;
	font-size: unset;
	padding: unset;
	margin-right: unset;
	height: unset;
	text-transform: unset;
	cursor: unset;
	transition: unset;
}
button:focus-visible {
	outline: 2px solid var(--primary-color);
	outline-offset: -2px;
}
button:active {
	background-color: unset;
	transform: unset;
}
button:hover {
	background: unset;
	border: unset;
}
</style>
