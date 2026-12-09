import { ref } from 'vue'
import { fetchData } from '@/utils/api'

const searchResult = ref({})
let requestSeq = 0

const emptySection = () => ({ data: [], hasLoaded: true })

async function performMainSearch(searchTerm) {
	// REPAIR: sequence guard + error shape. Previously a failed main search
	// rejected unhandled and Search.vue stayed on "Searching..." forever.
	const seq = ++requestSeq
	try {
		const data = await fetchData('mainSearch', { term: searchTerm })
		if (seq !== requestSeq) return
		searchResult.value = data
	} catch (error) {
		if (seq !== requestSeq) return
		searchResult.value = {
			QUERY: searchTerm,
			ORDER: [],
			TOP_RESULT: [],
			TRACK: emptySection(),
			ALBUM: emptySection(),
			ARTIST: emptySection(),
			PLAYLIST: emptySection(),
			ERROR: error?.message || 'Search failed'
		}
	}
}

export function useMainSearch() {
	return {
		searchResult,
		performMainSearch
	}
}
