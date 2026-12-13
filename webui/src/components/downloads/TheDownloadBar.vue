<template>
  <section
    id="download_tab_container"
    ref="container"
    class="block h-screen bg-panels-bg text-foreground"
    :class="{ 'tab-hidden': !isExpanded, 'w-8': !isExpanded }"
    :data-label="$t('downloads')"
    :aria-label="$t('downloads')"
    @transitionend="onTransitionEnd($event)"
  >
    <!-- Drag handler (mouse + keyboard) -->
    <div
      v-show="isExpanded"
      class="absolute w-4 h-full bg-grayscale-200"
      style="cursor: ew-resize"
      tabindex="0"
      role="separator"
      aria-orientation="vertical"
      :aria-label="$t('downloads')"
      :aria-valuemin="tabMinWidth"
      :aria-valuemax="tabMaxWidth"
      :aria-valuenow="cachedTabWidth"
      @mousedown.prevent="startDrag"
      @keydown.left.prevent="nudgeTabWidth(-10)"
      @keydown.right.prevent="nudgeTabWidth(10)"
    />

    <!-- Bar toggler -->
    <button
      id="toggle_download_tab"
      ref="toggler"
      type="button"
      :aria-expanded="isExpanded ? 'true' : 'false'"
      :aria-label="$t('globals.toggle_download_tab_hint')"
      class="m-1 text-2xl cursor-pointer material-icons queue-bar-btn"
      :class="{ 'ml-1': !isExpanded, 'ml-5': isExpanded }"
      :title="$t('globals.toggle_download_tab_hint')"
      @click.prevent="toggleDownloadTab"
    />

    <!-- Queue buttons -->
    <div
      class="absolute top-0 right-0 transition-all duration-200 ease-in-out"
      :class="{ 'opacity-0 invisible': !isExpanded, 'opacity-100 visible': isExpanded }"
    >
      <button
        v-if="clientMode"
        type="button"
        class="m-1 text-2xl cursor-pointer material-icons queue-bar-btn"
        :title="$t('globals.open_downloads_folder')"
        :aria-label="$t('globals.open_downloads_folder')"
        @click="openDownloadsFolder"
      >
        folder_open
      </button>
      <button
        type="button"
        class="m-1 text-2xl cursor-pointer material-icons queue-bar-btn"
        :title="$t('globals.clean_queue_hint')"
        :aria-label="$t('globals.clean_queue_hint')"
        @click="cleanQueue"
      >
        clear_all
      </button>
      <button
        type="button"
        class="m-1 text-2xl cursor-pointer material-icons queue-bar-btn"
        :title="$t('globals.cancel_queue_hint')"
        :aria-label="$t('globals.cancel_queue_hint')"
        @click="cancelQueue"
      >
        delete_sweep
      </button>
    </div>

    <div
      v-show="isExpanded"
      id="download_list"
      ref="list"
      class="w-full pr-2"
      :class="{ slim: isSlim }"
    >
      <QueueItem
        v-for="item in queueList"
        :key="item.uuid"
        :queue-item="item"
        :show-tags="showTags"
        @show-errors="showErrorsTab"
        @remove-item="onRemoveItem"
        @retry-download="onRetryDownload"
      />
    </div>
  </section>
</template>

<script>
import { mapActions, mapGetters } from 'vuex'
import QueueItem from '@components/downloads/QueueItem.vue'

import { socket } from '@/utils/socket'
import { toast } from '@/utils/toasts'
import { fetchData, postToServer } from '@/utils/api'

const tabMinWidth = 250
const tabMaxWidth = 500

export default {
	components: {
		QueueItem
	},
	data() {
		return {
			tabMinWidth,
			tabMaxWidth,
			cachedTabWidth: parseInt(localStorage.getItem('downloadTabWidth')) || 300,
			queue: [],
			queueList: {},
			queueComplete: [],
			isExpanded: localStorage.getItem('downloadTabOpen') === 'true'
		}
	},
	computed: {
		...mapGetters({
			clientMode: 'getClientMode',
			isSlim: 'getSlimDownloads',
			showTags: 'getShowBitrateTags'
		}),
		finishedWithoutErrors() {
			const isCompletedWithoutErrors = el => (el.status || '') === 'download finished' && !(el.errors || []).length

			return Object.values(this.queueList).filter(isCompletedWithoutErrors)
		}
	},
	created() {
		const checkIfToggleBar = keyEvent => {
			if (!(keyEvent.ctrlKey && keyEvent.key === 'b')) return

			this.toggleDownloadTab()
		}

		document.addEventListener('keyup', checkIfToggleBar)

		this.$on('hook:destroyed', () => {
			document.removeEventListener('keyup', checkIfToggleBar)
		})
	},
	mounted() {
		socket.on('startDownload', this.startDownload)
		socket.on('startConversion', this.startConversion)
		socket.on('finishConversion', this.finishConversion)
		socket.on('addedToQueue', this.addToQueue)
		socket.on('updateQueue', this.updateQueue)
		socket.on('removedFromQueue', this.removeFromQueue)
		socket.on('finishDownload', this.finishDownload)
		socket.on('removedAllDownloads', this.removeAllDownloads)
		socket.on('removedFinishedDownloads', this.removedFinishedDownloads)

		fetchData('getQueue')
			.then(res => {
				this.initQueue(res)
			})
			.catch(console.error)

		// NOTE: the slim class comes from the reactive `:class` binding on
		// #download_list; the old imperative classList.add here fought it.

		if (this.isExpanded) {
			this.setTabWidth(this.cachedTabWidth)
		}

		document.addEventListener('mouseup', this.onMouseUp)
		window.addEventListener('beforeunload', this.onBeforeUnload)
	},
	beforeDestroy() {
		// REPAIR: every listener registered in mounted() is removed here
		// (socket singleton handlers previously accumulated forever).
		socket.off('startDownload', this.startDownload)
		socket.off('startConversion', this.startConversion)
		socket.off('finishConversion', this.finishConversion)
		socket.off('addedToQueue', this.addToQueue)
		socket.off('updateQueue', this.updateQueue)
		socket.off('removedFromQueue', this.removeFromQueue)
		socket.off('finishDownload', this.finishDownload)
		socket.off('removedAllDownloads', this.removeAllDownloads)
		socket.off('removedFinishedDownloads', this.removedFinishedDownloads)
		document.removeEventListener('mouseup', this.onMouseUp)
		document.removeEventListener('mousemove', this.handleDrag)
		window.removeEventListener('beforeunload', this.onBeforeUnload)
	},
	methods: {
		onMouseUp() {
			document.removeEventListener('mousemove', this.handleDrag)
			localStorage.setItem('downloadTabWidth', this.cachedTabWidth)
		},
		onBeforeUnload() {
			localStorage.setItem('downloadTabWidth', this.cachedTabWidth)
		},
		onTransitionEnd(event) {
			if (event.target === this.$refs.container) {
				this.$refs.container.style.transition = ''
			}
		},
		...mapActions(['setErrors']),
		onRemoveItem(uuid) {
			socket.emit('removeFromQueue', uuid)
		},
		async onRetryDownload(uuid) {
			try {
				const result = await postToServer('retryDownload', { uuid })
				if (result && result.result === false) {
					toast(this.$t('toasts.loginFailed'), 'error')
					return false
				}
				return true
			} catch (error) {
				console.error(error)
				toast(this.$t('toasts.loginFailed'), 'error')
				return false
			}
		},
		setTabWidth(newWidth) {
			if (undefined === newWidth) {
				this.$refs.container.style.width = ''
				this.$refs.list.style.width = ''
			} else {
				this.$refs.container.style.width = newWidth + 'px'
				this.$refs.list.style.width = newWidth + 'px'
			}
		},
		initQueue(data) {
			// REPAIR: tolerate empty/partial payloads instead of throwing.
			const initQueue = Array.isArray(data?.queueOrder) ? data.queueOrder : []
			const currentItem = data?.current
			const initQueueList = data?.queue && typeof data.queue === 'object' ? data.queue : {}

			const initQueueComplete = Object.values(initQueueList)
				.filter(el => ['completed', 'withErrors', 'failed'].includes(el.status))
				.map(el => el.uuid)

			if (initQueueComplete && initQueueComplete.length) {
				initQueueComplete.forEach(item => {
					initQueueList[item].silent = true
					this.addToQueue(initQueueList[item])
				})
			}

			if (currentItem) {
				currentItem.silent = true
				this.addToQueue(currentItem, true)
			}

			initQueue.forEach(item => {
				if (!initQueueList[item]) return
				initQueueList[item].silent = true
				this.addToQueue(initQueueList[item])
			})
		},
		addToQueue(queueItem, current = false) {
			if (!queueItem) return

			if (Array.isArray(queueItem)) {
				if (queueItem.length === 0) return
				if (queueItem.length > 1) {
					queueItem.forEach(item => {
						item.silent = true
						this.addToQueue(item)
					})
					toast(this.$t('toasts.addedMoreToQueue', { n: queueItem.length }), 'playlist_add_check')
					return
				} else {
					queueItem = queueItem[0]
				}
			}

			// Add implicit values back
			queueItem.downloaded = queueItem.downloaded || 0
			queueItem.failed = queueItem.failed || 0
			queueItem.progress = queueItem.progress || 0
			queueItem.conversion = queueItem.conversion || 0
			queueItem.errors = queueItem.errors || []

			// * Here we have only queueItem objects
			this.$set(queueItem, 'current', current)
			this.$set(this.queueList, queueItem.uuid, queueItem)

			// * Used when opening the app in another tab
			// REPAIR: size 0 items (0+0==0) were wrongly marked finished.
			const itemIsAlreadyDownloaded =
				queueItem.size > 0 && queueItem.downloaded + queueItem.failed == queueItem.size

			if (itemIsAlreadyDownloaded) {
				const itemIsNotInCompletedQueue = !this.queueComplete.includes(queueItem.uuid)

				this.$set(this.queueList[queueItem.uuid], 'status', 'download finished')

				if (itemIsNotInCompletedQueue) {
					// * Add it
					this.queueComplete.push(queueItem.uuid)
				}
			} else {
				const itemIsNotInQueue = !this.queue.includes(queueItem.uuid)

				if (itemIsNotInQueue) {
					this.queue.push(queueItem.uuid)
				}
			}

			const needToStartDownload = !itemIsAlreadyDownloaded && ((queueItem.progress > 0 && queueItem.progress < 100) || current)

			if (needToStartDownload) {
				this.startDownload(queueItem.uuid)
			}

			if (!queueItem.silent) {
				toast(this.$t('toasts.addedToQueue', { item: queueItem.title }), 'playlist_add_check')
			}
		},
		updateQueue(update) {
			if (!update) return
			const { uuid, downloaded, failed, progress, conversion, error, data, errid, stack, postFailed } = update

			if (uuid && this.queueList[uuid]) {
				if (downloaded) {
					this.queueList[uuid].downloaded++
				}

				if (failed) {
					this.queueList[uuid].failed++
					this.queueList[uuid].errors.push({ message: error, data, errid, stack, type: update.type || 'track' })
				}

				if (progress !== undefined) {
					this.queueList[uuid].progress = progress
				}

				if (conversion !== undefined) {
					this.queueList[uuid].conversion = conversion
				}

				if (postFailed) {
					this.queueList[uuid].errors.push({ message: error, data, stack, type: 'post' })
				}
			}
		},
		removeFromQueue(uuid) {
			const index = this.queue.indexOf(uuid)

			if (index > -1) {
				this.$delete(this.queue, index)
				this.$delete(this.queueList, uuid)
			}
		},
		removeAllDownloads(currentItem) {
			this.queueComplete = []

			if (!currentItem) {
				this.queue = []
				this.queueList = {}
			} else {
				this.queue = [currentItem]

				const tempQueueItem = this.queueList[currentItem]

				this.queueList = {}
				this.queueList[currentItem] = tempQueueItem
			}
		},
		removedFinishedDownloads() {
			// TODO: Make this a computed property
			this.queueComplete = this.finishedWithoutErrors.map(el => el.uuid)

			this.queueComplete.forEach(uuid => {
				this.$delete(this.queueList, uuid)
			})

			this.queueComplete = []
		},
		toggleDownloadTab() {
			this.setTabWidth()

			this.$refs.container.style.transition = 'all 250ms ease-in-out'

			// Toggle returns a Boolean based on the action it performed
			this.isExpanded = !this.isExpanded

			if (this.isExpanded) {
				this.setTabWidth(this.cachedTabWidth)
			}

			localStorage.setItem('downloadTabOpen', this.isExpanded)
		},
		cleanQueue() {
			socket.emit('removeFinishedDownloads')
		},
		cancelQueue() {
			socket.emit('cancelAllDownloads')
		},
		openDownloadsFolder() {
			// if (this.clientMode) {
			window.api?.send('openDownloadsFolder')
			// }
		},
		nudgeTabWidth(delta) {
			const clamped = Math.min(tabMaxWidth, Math.max(tabMinWidth, this.cachedTabWidth + delta))
			this.cachedTabWidth = clamped
			this.setTabWidth(clamped)
			localStorage.setItem('downloadTabWidth', clamped)
		},
		handleDrag(event) {
			let newWidth = window.innerWidth - event.pageX + 2

			if (newWidth < tabMinWidth) {
				newWidth = tabMinWidth
			} else if (newWidth > tabMaxWidth) {
				newWidth = tabMaxWidth
			}

			this.cachedTabWidth = newWidth
			this.setTabWidth(newWidth)
		},
		startDrag() {
			document.addEventListener('mousemove', this.handleDrag)
		},
		startDownload(uuid) {
			if (!this.queueList[uuid]) return
			this.$set(this.queueList[uuid], 'status', 'downloading')
		},
		finishDownload(uuid) {
			const isInQueue = this.queue.includes(uuid) || this.queueComplete.includes(uuid)

			if (!isInQueue) return

			if (!this.queueList[uuid]) return
			this.$set(this.queueList[uuid], 'status', 'download finished')
			toast(this.$t('toasts.finishDownload', { item: this.queueList[uuid].title }), 'done')

			const index = this.queue.indexOf(uuid)

			if (index > -1) {
				this.queue.splice(index, 1)
				this.queueComplete.push(uuid)
			}

			if (this.queue.length <= 0) {
				toast(this.$t('toasts.allDownloaded'), 'done_all')
			}
		},
		startConversion(uuid) {
			if (!this.queueList[uuid]) return
			this.$set(this.queueList[uuid], 'status', 'converting')
			this.$set(this.queueList[uuid], 'conversion', 0)
		},
		finishConversion(downloadObject) {
			if (!downloadObject?.uuid || !this.queueList[downloadObject.uuid]) return
			this.$set(this.queueList[downloadObject.uuid], 'size', downloadObject.size)
		},
		async showErrorsTab(item) {
			await this.setErrors(item)

			// REPAIR: duplicate navigation rejected unhandled before.
			this.$router.push({ name: 'Errors' }).catch(() => {})
		}
	}
}
</script>

<style scoped>
.queue-bar-btn {
	background: none;
	border: 0;
	padding: 0;
	color: inherit;
	/* NOTE: no `font: inherit` here — it would override the Material Icons
	   font-family and render ligature names (folder_open…) as plain text. */
	line-height: 1;
}
.queue-bar-btn:focus-visible {
	outline: 2px solid var(--primary-color);
	outline-offset: 2px;
}
#toggle_download_tab {
	width: 25px;
	height: 25px;
}
#toggle_download_tab::before {
	font-family: 'Material Icons';
	font-style: normal;
	font-weight: 400;
	content: 'chevron_right';
}

/* REPAIR (responsive): on very narrow windows the expanded bar becomes a
   fixed drawer overlay instead of squeezing the content column away. */
@media (max-width: 640px) {
	#download_tab_container {
		position: fixed;
		right: 0;
		top: 0;
		z-index: 900;
		box-shadow: -6px 0 18px rgba(0, 0, 0, 0.35);
	}
}

#download_tab_container.tab-hidden
#toggle_download_tab::before {
	content: 'chevron_left';
}
#download_tab_container.tab-hidden::after {
	content: attr(data-label);
	display: flex;
	align-items: center;
	text-transform: capitalize;
	writing-mode: vertical-rl;
	line-height: 2rem;
}

#download_list {
	height: calc(100% - 32px);
	padding-left: 28px;
	overflow-y: scroll;
}
#download_list::-webkit-scrollbar {
	width: 10px;
}
#download_list::-webkit-scrollbar-track {
	background: var(--panels-background);
}
#download_list::-webkit-scrollbar-thumb {
	background: var(--panels-scroll);
	border-radius: 4px;
	width: 6px;
	padding: 0px 2px;
}
</style>
