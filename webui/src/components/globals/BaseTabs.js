/* eslint-disable vue/one-component-per-file */
import { defineComponent, h } from 'vue'

// API de render de Vue 3: h(tag, props, children). `ctx.data` de Vue 2 ya no
// existe; los attrs, clases, estilo y listeners llegan planos en `props`.

function isActiveClass(value) {
	if (!value) return false
	if (typeof value === 'string') return value.split(/\s+/).includes('active')
	if (Array.isArray(value)) return value.some(isActiveClass)
	if (typeof value === 'object') return Object.keys(value).some(key => key === 'active' && value[key])
	return false
}

export const BaseTab = defineComponent({
	name: 'BaseTab',
	inheritAttrs: false,
	setup(_props, { attrs, slots }) {
		return () =>
			h(
				'li',
				{
					...attrs,
					role: 'tab',
					'aria-selected': isActiveClass(attrs.class) ? 'true' : 'false',
					class: [attrs.class, 'section-tabs__tab', 'uppercase-first-letter']
				},
				slots.default?.()
			)
	}
})

export const BaseTabs = defineComponent({
	name: 'BaseTabs',
	inheritAttrs: false,
	setup(_props, { attrs, slots }) {
		return () =>
			h(
				'ul',
				{
					...attrs,
					role: 'tablist',
					class: [attrs.class, 'my-8', 'section-tabs']
				},
				slots.default?.()
			)
	}
})
