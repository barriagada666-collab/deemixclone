const state = () => ({
	artist: '',
	bitrate: '',
	cover: '',
	downloaded: 0,
	errors: [],
	failed: 0,
	id: '',
	progress: 0,
	silent: true,
	size: 0,
	title: '',
	type: '',
	uuid: ''
})

const actions = {
	setErrors({ commit }, payload) {
		commit('SET_ERRORS', payload)
	}
}

const getters = {
	getErrors: state => state
}

const mutations = {
	SET_ERRORS(state, payload) {
		// REPAIR: missing fields keep their defaults (writing undefined for
		// `errors` crashed the Errors page on .forEach), and the errors
		// array is cloned so the store never aliases the download queue's
		// live array.
		const source = payload && typeof payload === 'object' ? payload : {}
		for (const errorName in state) {
			// eslint-disable-next-line no-prototype-builtins
			if (!state.hasOwnProperty(errorName)) continue
			if (errorName === 'errors') {
				state.errors = Array.isArray(source.errors) ? [...source.errors] : []
			} else if (source[errorName] !== undefined) {
				state[errorName] = source[errorName]
			}
		}
	}
}

export default {
	state,
	getters,
	actions,
	mutations
}
