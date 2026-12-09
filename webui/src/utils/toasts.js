import Toastify from 'toastify-js'
import 'toastify-js/src/toastify.css'
import '@/styles/css/toasts.css'

const sharedOptions = {
	gravity: 'bottom',
	position: 'left'
}

const toastsWithId = {}
const dismissTimers = {}

function escapeAttrValue(value) {
	return String(value).replace(/["\\]/g, '\\$&')
}

function queryToastsById(id) {
	return document.querySelectorAll(`div.toastify[toast_id="${escapeAttrValue(id)}"]`)
}

function buildIconNode(icon) {
	const iconNode = document.createElement('span')
	iconNode.classList.add('toast-icon')

	if (icon == null) {
		iconNode.appendChild(document.createTextNode(''))
	} else if (icon === 'loading') {
		const loader = document.createElement('div')
		loader.classList.add('circle-loader')
		iconNode.appendChild(loader)
	} else {
		const materialIcon = document.createElement('i')
		materialIcon.classList.add('material-icons')
		materialIcon.appendChild(document.createTextNode(icon))
		iconNode.appendChild(materialIcon)
	}
	return iconNode
}

function scheduleDismiss(id, toastObj) {
	// REPAIR: clear any previous timer for this id (repeated updates used
	// to race: an older timer deleted the map entry under a newer toast).
	if (dismissTimers[id]) clearTimeout(dismissTimers[id])
	dismissTimers[id] = setTimeout(() => {
		delete dismissTimers[id]
		toastObj.hideToast()
		delete toastsWithId[id]
	}, 3000)
}

export const toast = function (msg, icon = null, dismiss = true, id = null) {
	// REPAIR: if a previous toast with this id already expired (its DOM node
	// is gone), fall through and create a fresh one instead of updating a
	// ghost entry that never renders.
	const existingElements = id && toastsWithId[id] ? queryToastsById(id) : []

	if (existingElements.length > 0) {
		const toastObj = toastsWithId[id]

		if (msg) {
			existingElements.forEach(toastEl => {
				toastEl.querySelectorAll('.toast-message').forEach(message => {
					message.innerText = msg
				})
			})
		}

		if (icon) {
			existingElements.forEach(toastEl => {
				toastEl.querySelectorAll('.toast-icon').forEach(toastIcon => {
					// REPAIR: clone per target — reusing one node moved it,
					// leaving only the last toast with an icon.
					toastIcon.parentNode.replaceChild(buildIconNode(icon), toastIcon)
				})
			})
		}
		if (dismiss !== null && dismiss) {
			existingElements.forEach(toastEl => {
				toastEl.classList.add('dismissable')
			})
			scheduleDismiss(id, toastObj)
		}
	} else {
		if (id) {
			delete toastsWithId[id]
			if (dismissTimers[id]) {
				clearTimeout(dismissTimers[id])
				delete dismissTimers[id]
			}
		}

		const iconNode = buildIconNode(icon)
		const messageNode = document.createElement('span')
		messageNode.classList.add('toast-message')
		messageNode.appendChild(document.createTextNode(msg))

		const toastNode = document.createElement('toast')
		toastNode.appendChild(iconNode)
		toastNode.appendChild(messageNode)

		const toastObj = Toastify({
			...sharedOptions,
			node: toastNode,
			duration: dismiss ? 3000 : 0,
			className: dismiss ? 'dismissable' : '',
			onClick() {
				let dismissable = true

				if (id) {
					const toastClasses = document.querySelector(`div.toastify[toast_id="${escapeAttrValue(id)}"]`)?.classList

					if (toastClasses) {
						dismissable = Array.prototype.slice.call(toastClasses).includes('dismissable')
					}
				}
				if (toastObj && dismissable) {
					toastObj.hideToast()

					if (id) {
						delete toastsWithId[id]
						if (dismissTimers[id]) {
							clearTimeout(dismissTimers[id])
							delete dismissTimers[id]
						}
					}
				}
			},
			offset: {
				x: localStorage.getItem('slimSidebar') === 'true' ? '3rem' : '14rem'
			}
		}).showToast()

		// Announce to assistive technology.
		toastObj.toastElement?.setAttribute('aria-live', 'polite')

		if (id) {
			toastsWithId[id] = toastObj

			toastObj.toastElement.setAttribute('toast_id', id)
		}
	}
}
