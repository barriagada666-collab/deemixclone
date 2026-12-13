<template>
  <aside
    id="sidebar"
    :class="{ 'slim-sidebar w-12': isSlim }"
    :style="{ minWidth: isSlim ? null : '14rem' }"
    aria-label="sidebar"
    class="top-0 left-0 flex flex-col h-screen bg-panels-bg text-foreground"
    role="navigation"
  >
    <div
      class="deemix-icon-container"
      v-html="deemixIcon"
    />
    <router-link
      v-for="link in links"
      :key="link.name"
      :aria-label="$t(link.label)"
      :title="isSlim ? $t(link.label) : undefined"
      :class="{ 'bg-background-main': activeTablink === link.name }"
      :to="{ name: link.routerName }"
      class="relative flex items-center h-16 no-underline group main_tablinks hover:bg-background-main text-foreground"
    >
      <i
        :class="{ 'text-primary': activeTablink === link.name }"
        class="p-2 text-3xl material-icons side_icon group-hover:text-primary"
      >
        {{ link.icon }}
      </i>
      <span
        :class="{ hidden: isSlim }"
        class="ml-3 overflow-hidden capitalize whitespace-no-wrap main-tablinks-text"
      >
        {{ $t(link.label) }}
      </span>
      <span
        v-if="link.name === 'about' && updateAvailable"
        id="update-notification"
        class="absolute w-3 h-3 bg-red-600 rounded-full"
      />
    </router-link>

    <div
      id="theme_selector"
      :class="{ 'inline-grid gap-2': isSlim }"
      aria-label="theme selector"
      class="flex h-12 mt-5"
      role="group"
    >
      <i class="p-2 text-3xl transition-all duration-500 cursor-default material-icons side_icon side_icon--theme">
        brush
      </i>
      <div
        id="theme_togglers"
        :class="{ 'inline-grid gap-2': isSlim }"
        class="relative flex items-center w-full justify-evenly"
      >
        <!-- REPAIR: real <button>s — the old <div @click> toggles were
				     unreachable by keyboard and invisible to assistive tech. -->
        <button
          v-for="theme of THEMES"
          :key="theme"
          type="button"
          :aria-label="theme"
          :aria-pressed="currentTheme === theme ? 'true' : 'false'"
          :class="[{ 'theme_toggler--active': currentTheme === theme }, `theme_toggler--${theme}`]"
          class="w-6 h-6 border rounded-full cursor-pointer theme_toggler border-grayscale-500 gap"
          @click="currentTheme = theme"
        />
      </div>
    </div>
  </aside>
</template>

<script>
import { computed, defineComponent, reactive, toRefs , getCurrentInstance } from 'vue'

import { links } from '@/data/sidebar'
import { useTheme } from '@/use/theme'

import deemixIcon from '@/assets/deemix-icon.svg'

export default defineComponent({
	setup() {
		const root = getCurrentInstance().proxy
		const activeTab = links.find(link => link.routerName === root.$route.name)

		const state = reactive({
			activeTablink: activeTab ? activeTab.name : 'home',
			links
		})
		const { THEMES, currentTheme } = useTheme()

		/* === Add update notification near info === */
		const updateAvailable = computed(() => root.$store.state.appInfo.updateAvailable)

		const unregisterAfterEach = root.$router.afterEach(to => {
			const linkInSidebar = state.links.find(link => link.routerName === to.name)

			if (!linkInSidebar) return

			state.activeTablink = linkInSidebar.name
		})

		if (typeof unregisterAfterEach === 'function') {
			root.$on('hook:destroyed', unregisterAfterEach)
		}

		return {
			...toRefs(state),
			updateAvailable,
			THEMES,
			currentTheme,
			isSlim: computed(() => root.$store.getters.getSlimSidebar),
			deemixIcon
		}
	}
})
</script>

<style scoped>
.deemix-icon-container {
	display: grid;
	place-content: center;
}
.slim-sidebar .deemix-icon-container {
	margin: 0.5rem 0;
}
.slim-sidebar .deemix-icon-container::v-deep svg {
	height: 30px;
}
.deemix-icon-container::v-deep svg {
	height: 75px;
}

#update-notification {
	top: 12px;
	right: 14px;
}

.slim-sidebar #update-notification {
	right: 6px;
}

/* REPAIR (responsive): below 980px the sidebar collapses to icon-only
   regardless of the slim setting, so the content keeps usable width.
   The inline min-width binding is overridden with !important. */
@media (max-width: 980px) {
	#sidebar {
		min-width: 3.25rem !important;
		width: 3.25rem;
	}
	#sidebar .main-tablinks-text {
		display: none;
	}
	#sidebar #theme_selector {
		flex-direction: column;
		height: auto;
	}
	#sidebar #theme_togglers {
		flex-direction: column;
		gap: 0.5rem;
	}
	#sidebar #update-notification {
		right: 6px;
	}
}

.theme_toggler {
	transition: border 200ms ease-in-out;
}
.theme_toggler--active {
	border-width: 3px;
}
.theme_toggler--light {
	background-color: #fff;
}
.theme_toggler--dark {
	background-color: #141414;
}
.theme_toggler--purple {
	background: #460eaf;
}
</style>
