<template>
  <div>
    <h1 class="mb-8 text-5xl">
      {{ $t('errors.title', { name: title }) }}
    </h1>

    <table
      v-if="errors.length >= 1"
      class="table table--tracklist"
    >
      <tbody>
        <tr>
          <th>ID</th>
          <th class="uppercase-first-letter">
            {{ $t('globals.listTabs.artist', 1) }}
          </th>
          <th class="uppercase-first-letter">
            {{ $t('globals.listTabs.title', 1) }}
          </th>
          <th class="uppercase-first-letter">
            {{ $t('globals.listTabs.error', 1) }}
          </th>
        </tr>
        <tr
          v-for="(error, index) in errors"
          :key="`${error.data.id}-${index}`"
        >
          <td>{{ error.data && error.data.id }}</td>
          <td>{{ error.data && error.data.artist }}</td>
          <td>{{ error.data && error.data.title }}</td>
          <td>
            <span :title="error.stack">
              {{ error.errid ? $t(`errors.ids.${error.errid}`, { 'bitrate': downloadBitrate }) : error.message }}
            </span>
          </td>
        </tr>
      </tbody>
    </table>
    <div v-if="postErrors.length >= 1">
      <h2>{{ $t('errors.postTitle') }}</h2>
      <table class="table table--tracklist">
        <tbody>
          <tr>
            <th>ID</th>
            <th class="uppercase-first-letter">
              {{ $t('globals.listTabs.empty') }}
            </th>
            <th class="uppercase-first-letter">
              {{ $t('globals.listTabs.error', 1) }}
            </th>
          </tr>
          <tr
            v-for="(error, index) in postErrors"
            :key="`${error.data.id}-${index}`"
          >
            <td>{{ error.data && error.data.position }}</td>
            <td><span v-if="error.data.id">{{ error.data && error.data.artist }} - {{ error.data && error.data.title }}</span></td>
            <td><span :title="error.stack">{{ error.errid ? $t(`errors.ids.${error.errid}`) : error.message }}</span></td>
          </tr>
        </tbody>
      </table>
    </div>
  </div>
</template>

<script>
import { mapGetters } from 'vuex'

export default {
	data() {
		return {
			BITRATE_LABELS: {
				15: '360 HQ',
				14: '360 MQ',
				13: '360 LQ',
				9: 'FLAC',
				3: '320kbps',
				1: '128kbps',
				8: '128kbps',
				0: 'MP3'
			}
		}
	},
	computed: {
		...mapGetters(['getErrors']),
		title() {
			return `${this.getErrors.artist} - ${this.getErrors.title}`
		},
		errors() {
			let errors = []
			this.getErrors.errors.forEach(error => {
				if(!error.type || error.type === "track") errors.push(error)
			})
			return errors
		},
		postErrors() {
			let errors = []
			this.getErrors.errors.forEach(error => {
				if(error.type === "post") errors.push(error)
			})
			return errors
		},
		downloadBitrate(){
			return this.BITRATE_LABELS[this.getErrors.bitrate]
		}
	}
}
</script>

<style></style>
