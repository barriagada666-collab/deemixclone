import { createI18n } from 'vue-i18n'

import { locales } from '@/lang'

const storedLocale = localStorage.getItem('locale')
const DEFAULT_LANG = storedLocale || 'en'

document.querySelector('html').setAttribute('lang', DEFAULT_LANG)

// Vue I18n 11 (Composition API): la pluralización usa Intl.PluralRules,
// que ya aplica las reglas del ruso (la antigua regla manual `ru` sobraba).
const i18n = createI18n({
	legacy: false,
	globalInjection: true,
	locale: DEFAULT_LANG,
	fallbackLocale: 'en',
	messages: locales
})

export default i18n
