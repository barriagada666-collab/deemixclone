<template>
  <div
    v-show="open"
    id="modal_quality"
    ref="modal"
    class="smallmodal"
    role="dialog"
    aria-modal="true"
    aria-label="Quality"
    @click="tryToDownloadTrack($event)"
  >
    <div class="smallmodal-content">
      <button
        ref="firstButton"
        class="btn btn-primary quality-button"
        data-quality-value="9"
      >
        {{ $t('globals.download', { thing: 'FLAC' }) }}
      </button>
      <button
        class="btn btn-primary quality-button"
        data-quality-value="3"
      >
        {{ $t('globals.download', { thing: 'MP3 320kbps' }) }}
      </button>
      <button
        class="btn btn-primary quality-button"
        data-quality-value="1"
      >
        {{ $t('globals.download', { thing: 'MP3 128kbps' }) }}
      </button>
      <button
        class="btn btn-primary quality-button"
        data-quality-value="15"
      >
        {{ $t('globals.download', { thing: '360 Reality Audio [HQ]' }) }}
      </button>
      <button
        class="btn btn-primary quality-button"
        data-quality-value="14"
      >
        {{ $t('globals.download', { thing: '360 Reality Audio [MQ]' }) }}
      </button>
      <button
        class="btn btn-primary quality-button"
        data-quality-value="13"
      >
        {{ $t('globals.download', { thing: '360 Reality Audio [LQ]' }) }}
      </button>
    </div>
  </div>
</template>

<script>
import { sendAddToQueue } from '@/utils/downloads'
import EventBus from '@/utils/EventBus'

export default {
	data: () => ({
		open: false,
		url: '',
		closeTimer: null
	}),
	mounted() {
		EventBus.$on('QualityModal:open', this.openModal)
		this.$refs.modal.addEventListener('animationend', this.handleAnimationEnd)
		document.addEventListener('keydown', this.onKeydown)
	},
	beforeUnmount() {
		EventBus.$off('QualityModal:open', this.openModal)
		this.$refs.modal?.removeEventListener('animationend', this.handleAnimationEnd)
		document.removeEventListener('keydown', this.onKeydown)
		this.clearCloseTimer()
	},
	methods: {
		tryToDownloadTrack(event) {
			const { target } = event

			// If true, the click did not happen on a button but outside
			if (!target.matches('.quality-button')) {
				this.closeModal()
				return
			}

			sendAddToQueue(this.url, target.dataset.qualityValue)
			this.closeModal()
		},
		openModal(link) {
			this.url = link
			this.clearCloseTimer()
			this.open = true
			this.$refs.modal.classList.add('animated', 'fadeIn')
			this.$nextTick(() => this.$refs.firstButton?.focus())
		},
		closeModal() {
			// REPAIR: never depend on a CSS animation event to close (the
			// animate.css keyframes were never imported, so the modal could
			// trap the whole UI forever). Fade class + timer fallback.
			this.$refs.modal.classList.add('animated', 'fadeOut')
			this.clearCloseTimer()
			this.closeTimer = setTimeout(() => {
				this.open = false
			}, 350)
		},
		clearCloseTimer() {
			if (this.closeTimer) {
				clearTimeout(this.closeTimer)
				this.closeTimer = null
			}
		},
		onKeydown(event) {
			if (this.open && event.key === 'Escape') this.closeModal()
		},
		handleAnimationEnd(event) {
			if (event.animationName === 'modalFadeOut') {
				this.clearCloseTimer()
				this.open = false
			}
		}
	}
}
</script>

<style>
.smallmodal {
	position: fixed;
	z-index: 1250;
	left: 0;
	top: 0;
	width: 100%;
	height: 100%;
	overflow: auto;
	background-color: hsla(0, 0%, 0%, 0.4);
	animation-duration: 0.3s;
}

.smallmodal-content {
	--modal-content-width: 95%;
	background-color: transparent;
	margin: auto;
	width: var(--modal-content-width);
	position: relative;
	top: 50%;
	transform: translateY(-50%);
}
@media only screen and (min-width: 601px) {
	.smallmodal-content {
		--modal-content-width: 85%;
	}
}
@media only screen and (min-width: 993px) {
	.smallmodal-content {
		--modal-content-width: 70%;
	}
}


.smallmodal-content button {
	width: 100%;
	margin-bottom: 8px;
}

/* Local fade animation (animate.css was never imported, so the
   `animated fadeIn/fadeOut` classes did nothing). */
.animated {
	animation-duration: 0.3s;
	animation-fill-mode: both;
}
.fadeIn {
	animation-name: modalFadeIn;
}
.fadeOut {
	animation-name: modalFadeOut;
}
@keyframes modalFadeIn {
	from { opacity: 0; }
	to { opacity: 1; }
}
@keyframes modalFadeOut {
	from { opacity: 1; }
	to { opacity: 0; }
}
</style>
