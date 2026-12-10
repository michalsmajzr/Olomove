<script setup lang="ts">
import { authRedirect } from '~/utils/authRedirect'
import { loadAuthConfiguration } from '~/utils/authConfiguration'
import { loadGoogleIdentity, renderGoogleButton } from '~/utils/googleIdentity'

const props = defineProps<{ signup?: boolean, link?: boolean }>()
const route = useRoute()
const config = useRuntimeConfig()
const toast = useToast()
const target = ref<HTMLElement>()
const loading = ref(false)
const unavailable = ref(false)
const failed = ref(false)
let active = true
let csrfToken = ''

async function authenticate(response: { credential: string }) {
  if (!active || loading.value) return
  loading.value = true
  try {
    const user = await $fetch<{ roles: string[] }>(`${config.public.apiBase}/api/auth/google${props.link ? '/link' : ''}`, {
      method: 'POST', credentials: 'include',
      headers: { 'X-CSRF-TOKEN': csrfToken },
      body: { credential: response.credential }
    })
    if (props.link) toast.add({ title: 'Google je propojený s vaším účtem.', color: 'success' })
    await navigateTo(authRedirect(user.roles, props.link ? undefined : route.query.link))
  } catch (error: unknown) {
    const response = error as { data?: { code?: string, message?: string }, statusCode?: number }
    if (!props.link && response.data?.code === 'account_exists') {
      await navigateTo('/login?link=google')
      return
    }
    if (props.link && response.statusCode === 401) {
      await navigateTo('/login?link=google')
      return
    }
    toast.add({
      title: 'Přihlášení přes Google se nepodařilo',
      description: response.data?.message ?? 'Zkuste to prosím znovu.',
      color: 'error'
    })
  } finally {
    loading.value = false
  }
}

async function initialize() {
  failed.value = false
  try {
    const settings = await loadAuthConfiguration<{ clientId?: string, csrfToken?: string }>(`${config.public.apiBase}/api/auth/google/configuration`)
    if (!active) return
    if (!settings.clientId || !settings.csrfToken) {
      unavailable.value = true
      return
    }
    csrfToken = settings.csrfToken
    const id = await loadGoogleIdentity()
    if (active && target.value) renderGoogleButton(id, target.value, settings.clientId, !!props.signup, authenticate)
  } catch {
    if (active) failed.value = true
  }
}

onMounted(initialize)
onBeforeUnmount(() => {
  active = false
})
</script>

<template>
  <div class="space-y-4">
    <p
      v-if="props.link"
      class="text-sm text-slate-500"
    >
      Vyberte Google účet, který chcete propojit.
    </p>
    <div
      v-else
      class="flex items-center gap-3 text-sm text-slate-400"
    >
      <span class="h-px flex-1 bg-slate-200" />
      <span>nebo</span>
      <span class="h-px flex-1 bg-slate-200" />
    </div>
    <p
      v-if="unavailable"
      class="text-center text-sm text-slate-500"
    >
      Přihlášení přes Google bude brzy dostupné.
    </p>
    <div
      v-else-if="failed"
      class="space-y-2 text-center"
    >
      <p class="text-sm text-slate-500">
        Google se nepodařilo načíst.
      </p>
      <UButton
        label="Zkusit znovu"
        color="neutral"
        variant="outline"
        @click="initialize"
      />
    </div>
    <div
      v-show="!unavailable && !failed"
      class="flex justify-center"
      :class="{ 'pointer-events-none opacity-50': loading }"
      :aria-busy="loading"
    >
      <div
        ref="target"
        class="w-full max-w-[400px]"
      />
    </div>
    <p
      v-if="loading"
      role="status"
      class="text-center text-sm text-slate-500"
    >
      Přihlašování…
    </p>
  </div>
</template>
