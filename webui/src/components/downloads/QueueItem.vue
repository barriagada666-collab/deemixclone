<template>
  <div
    class="download-object"
    :data-link-only="generateLink"
  >
    <div class="download-info">
      <div class="relative coverart rounded">
        <img
          width="75px"
          :src="queueItem.cover"
          :alt="`Cover ${queueItem.title}`"
        >
        <span
          v-if="showTags"
          class="tag"
        >{{ bitrateText }}</span>
      </div>

      <div class="download-info-data">
        <span class="download-line">
          <i
            v-if="queueItem.explicit"
            class="material-icons explicit-icon"
          >explicit</i> {{ queueItem.title }}
        </span>
        <span class="download-slim-separator"> - </span>
        <span>{{ queueItem.artist }}</span>
      </div>

      <div
        class="download-info-status"
        style="text-align: center"
      >
        <span class="download-line"> {{ queueItem.downloaded + queueItem.failed }}/{{ queueItem.size }} </span>

        <button
          v-if="hasFails"
          type="button"
          class="flex items-center queue-icon-btn"
          style="justify-content: center"
          :aria-label="$t('globals.listTabs.error', 1)"
          @click="$emit('show-errors', queueItem)"
        >
          {{ queueItem.failed }}
          <i
            class="material-icons"
            aria-hidden="true"
          >error_outline</i>
        </button>
      </div>
    </div>

    <div class="download-bar">
      <div
        class="progress"
        role="progressbar"
        :aria-valuemin="0"
        :aria-valuemax="100"
        :aria-valuenow="barWidth"
      >
        <div
          :class="barClass"
          :style="barStyle"
        />
      </div>
      <button
        v-if="!isLoading && isActionable"
        type="button"
        class="material-icons queue_icon queue-icon-btn clickable"
        :aria-label="resultIconText"
        @click="onResultIconClick"
      >
        {{ resultIconText }}
      </button>
      <i
        v-else-if="!isLoading"
        class="material-icons queue_icon"
        aria-hidden="true"
      >
        {{ resultIconText }}
      </i>
      <div
        v-else
        class="circle-loader"
      />
    </div>
  </div>
</template>

<script>
const possibleStates = ['converting', 'downloading', 'download finished', 'completed']

export default {
		props: {
		queueItem: {
			type: Object,
			default: () => ({})
		},
		showTags: Boolean
	},
emits: [
		'show-errors',
		'retry-download',
		'remove-item'
	],
	data() {
		return {
			isLoading: false
		}
	},
	computed: {
		hasFails() {
			return this.queueItem.failed >= 1
		},
		hasErrors() {
			return (this.queueItem.errors || []).length >= 1
		},
		allFailed() {
			let allFailed = false

			if (this.queueItem.status === 'download finished') {
				allFailed = this.queueItem.size !== 0 && this.queueItem.failed === this.queueItem.size
			}

			return allFailed
		},
		finishedWithFails() {
			return this.queueItem.status === 'download finished' && (this.hasFails || this.hasErrors)
		},
		isDeterminateStatus() {
			return possibleStates.includes(this.queueItem.status)
		},
		barClass() {
			return {
				converting: this.queueItem.status === 'converting',
				indeterminate: !this.isDeterminateStatus,
				determinate: this.isDeterminateStatus
			}
		},
		barWidth() {
			const width = parseInt(this.barStyle.width, 10)
			return Number.isFinite(width) ? Math.max(0, Math.min(100, width)) : 0
		},
		isActionable() {
			return (
				this.finishedWithFails ||
				this.resultIconText === 'delete_forever' ||
				this.queueItem.status === 'downloading' ||
				this.queueItem.status === 'converting'
			)
		},
		barStyle() {
			let width = 0
			let backgroundColor = 'var(--primary-color)'

			if (this.hasFails || this.hasErrors) {
				// Orange
				backgroundColor = 'hsl(33, 100%, 47%)'
			} else {
				// Green
				backgroundColor = 'hsl(150, 76%, 34%)'
			}

			if (this.allFailed) {
				// Red
				backgroundColor = 'hsl(360, 100%, 35%)'
			}

			if (this.queueItem.status === 'download finished') {
				width = 100
			}

			if (this.queueItem.status === 'downloading') {
				width = this.queueItem.progress
			}

			if (this.queueItem.status === 'converting') {
				width = Math.max(0, Math.min(100, this.queueItem.conversion || 0))
				backgroundColor = 'hsl(46, 100%, 50%)'
			}

			return {
				width: `${width}%`,
				backgroundColor
			}
		},
		resultIconText() {
			let text = 'delete_forever'

			if (this.queueItem.status === 'download finished') {
				if (!(this.hasFails || this.hasErrors)) {
					text = 'done'
				} else if (this.queueItem.failed >= this.queueItem.size) {
					text = 'error'
				} else {
					text = 'warning'
				}
			}

			return text
		},
		generateLink() {
			const id = String(this.queueItem.id ?? '')
			switch (this.queueItem.type) {
				case "track":
					return `https://deezer.com/track/${id}`
				case "album":
					return `https://deezer.com/album/${id}`
				case "playlist":
					if (id.endsWith("_top_track")) return `https://www.deezer.com/artist/${id.slice(0, -10)}/top_track`
					return `https://deezer.com/playlist/${id}`
				case "spotify_playlist":
					return `https://open.spotify.com/playlist/${id}`
				default:
					return ""
			}
		},
		bitrateText() {
			switch (parseInt(this.queueItem.bitrate)) {
				case 9: return "FLAC";
				case 3: return "320";
				case 1: return "128";
				case 15: return "360HQ";
				case 14: return "360MQ";
				case 13: return "360LQ";
				default: return "MISC";
			}
		}
	},
	watch: {
		'queueItem.status'() {
			// REPAIR: the spinner was never reset if the server did not
			// remove the item; any status change clears it.
			this.isLoading = false
		}
	},
	methods: {
		onResultIconClick() {
			if (this.isLoading) return

			if (this.finishedWithFails) {
				this.isLoading = true
				this.$emit('retry-download', this.queueItem.uuid)
				return
			}

			if (
				this.queueItem.status === 'downloading' ||
				this.queueItem.status === 'converting' ||
				!this.isDeterminateStatus
			) {
				this.isLoading = true
				this.$emit('remove-item', this.queueItem.uuid)
			}
		}
	}
}
</script>

<style>
.download-object {
	padding-bottom: 8px;
}
.download-object .download-info {
	display: flex;
	align-items: center;
}
.download-object .download-info .coverart {
	height: 75px;
	width: 75px;
	flex: 0 0 75px;
	overflow: hidden;
}
.download-object .download-info .coverart .tag {
	position: absolute;
	bottom: 0px;
	right: 0px;
}
.download-object .download-info .download-line {
	display: block;
}
.download-object .download-info .download-line .explicit-icon {
	vertical-align: bottom;
}
.download-object .download-info .download-slim-separator {
	display: none;
}
.download-object .download-info-data {
	flex: 1 50%;
	margin-left: 8px;
	overflow: hidden;
}
.download-object .download-info-status {
	flex: 1 15%;
	margin-left: 8px;
	width: 80px;
}
.download-object > .download-bar {
	display: flex;
	align-items: center;
	height: 24px;
}
.download-object > .download-bar > .queue_icon {
	cursor: default;
	margin-left: 8px;
}
.queue-icon-btn {
	background: none;
	border: 0;
	padding: 0;
	color: inherit;
	/* no font:inherit — would override the Material Icons font (see DownloadBar) */
	line-height: 1;
}
.queue-icon-btn:focus-visible {
	outline: 2px solid var(--primary-color);
	outline-offset: 2px;
}
.download-object > .download-bar > .progress {
	margin: 0;
}

#download_list:not(.slim) .download-line {
	overflow: hidden;
	white-space: nowrap;
	text-overflow: ellipsis;
}

#download_list.slim > .download-object .download-info {
	display: block;
}
#download_list.slim > .download-object .download-info .coverart {
	display: none;
}
#download_list.slim > .download-object .download-info .download-line {
	display: inline-block;
}
#download_list.slim > .download-object .download-info .download-slim-separator {
	display: inline-block;
}
#download_list.slim > .download-object .download-info-data {
	width: calc(80% - 16px);
	display: inline-block;
	padding-left: 0;
}
#download_list.slim > .download-object .download-info-status {
	width: 20%;
	display: inline-block;
	float: right;
}

.progress {
	position: relative;
	height: 4px;
	display: block;
	width: 100%;
	background-color: var(--secondary-background);
	border-radius: 2px;
	margin: 0.5rem 0 1rem 0;
	overflow: hidden;
}
.progress .determinate {
	position: absolute;
	top: 0;
	left: 0;
	bottom: 0;
	background-color: var(--primary-color);
	transition: width 0.3s linear;
}
.progress .converting {
	background-color: var(--secondary-color);
	transition: none !important;
}
.progress .indeterminate {
	background-color: var(--primary-color);
}
.progress .indeterminate::before {
	content: '';
	position: absolute;
	background-color: inherit;
	top: 0;
	left: 0;
	bottom: 0;
	will-change: left, right;
	animation: indeterminate 2.1s cubic-bezier(0.65, 0.815, 0.735, 0.395) infinite;
}
.progress .indeterminate::after {
	content: '';
	position: absolute;
	background-color: inherit;
	top: 0;
	left: 0;
	bottom: 0;
	will-change: left, right;
	animation: indeterminate-short 2.1s cubic-bezier(0.165, 0.84, 0.44, 1) infinite;
	animation-delay: 1.15s;
}

@keyframes indeterminate {
	0% {
		left: -35%;
		right: 100%;
	}
	60% {
		left: 100%;
		right: -90%;
	}
	100% {
		left: 100%;
		right: -90%;
	}
}

@keyframes indeterminate-short {
	0% {
		left: -200%;
		right: 100%;
	}
	60% {
		left: 107%;
		right: -8%;
	}
	100% {
		left: 107%;
		right: -8%;
	}
}
</style>
