import { ref } from 'vue'
import { fetchData } from '@/utils/api'

const result = ref({})
let requestSeq = 0

async function performSearch({ term, type, start = 0, nb = 30 }) {
	// REPAIR: sequence guard — a slow earlier response must not overwrite a
	// newer search/tab result; failures surface as an error result instead
	// of an unhandled rejection leaving the tab on its loading placeholder.
	const seq = ++requestSeq
	try {
		const data = await fetchData('search', {
			term,
			type,
			start,
			nb
		})
		if (seq !== requestSeq) return
		result.value = data
	} catch (error) {
		if (seq !== requestSeq) return
		result.value = {
			data: [],
			total: 0,
			next: '',
			type,
			error: error?.message || 'Search failed'
		}
	}
}

export function useSearch() {
	return {
		result,
		performSearch
	}
}
