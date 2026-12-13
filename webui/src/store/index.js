import { createStore } from 'vuex'

import appInfo from '@/store/modules/appInfo'
import login from '@/store/modules/login'
import errors from '@/store/modules/errors'

export default createStore({
	modules: {
		appInfo,
		login,
		errors
	},
	strict: process.env.NODE_ENV !== 'production'
})
