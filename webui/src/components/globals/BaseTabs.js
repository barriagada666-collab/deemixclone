/* eslint-disable vue/one-component-per-file */
import { defineComponent } from 'vue'

// https://vuejs.org/v2/guide/render-function.html
// https://vuejs.org/v2/guide/render-function.html#createElement-Arguments

function isActiveClass(value) {
	if (!value) return false
	if (typeof value === 'string') return value.split(/\s+/).includes('active')
	if (Array.isArray(value)) return value.some(isActiveClass)
	if (typeof value === 'object') return Object.keys(value).some(key => key === 'active' && value[key])
	return false
}

export const BaseTab = defineComponent({
	name: 'BaseTab',
	functional: true,
	render(h, ctx) {
		// REPAIR: forward attrs/style too (previously dropped silently) and
		// expose tab semantics for assistive technology.
		const data = { ...ctx.data }
		data.attrs = { ...(ctx.data.attrs || {}), role: 'tab' }
		data.attrs['aria-selected'] = isActiveClass(ctx.data.class) ? 'true' : 'false'
		data.style = ctx.data.style

		return h(
			'li',
			{
				...data,
				class: [ctx.data.class, 'section-tabs__tab', 'uppercase-first-letter'],
				on: ctx.data.on
			},
			ctx.slots().default
		)
	}
})

export const BaseTabs = defineComponent({
	name: 'BaseTabs',
	functional: true,
	render(h, ctx) {
		const data = { ...ctx.data }
		data.attrs = { ...(ctx.data.attrs || {}), role: 'tablist' }
		data.style = ctx.data.style

		return h(
			'ul',
			{
				...data,
				class: [ctx.data.class, 'my-8', 'section-tabs'],
				on: ctx.data.on
			},
			ctx.slots().default
		)
	}
})
