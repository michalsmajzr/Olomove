<script setup lang="ts">
import { authRedirect } from '~/utils/authRedirect'
import { loadGoogleIdentity, renderGoogleButton } from '~/utils/googleIdentity'

const props = defineProps<{ signup?: boolean }>()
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
    const user = await $fetch<{ roles: string[] }>(`${config.public.apiBase}/api/auth/google`, {
      method: 'POST', credentials: 'include',
      headers: { 'X-CSRF-TOKEN': csrfToken },
      body: { credential: response.credential }
    })
    await navigateTo(authRedirect(user.roles))
  } catch (error: unknown) {
    const response = error as { data?: { message?: string } }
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
    const settings = await $fetch<{ clientId?: string, csrfToken?: string }>(`${config.public.apiBase}/api/auth/google/configuration`, {
      credentials: 'include'
    })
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
    <div class="flex items-center gap-3 text-sm text-slate-400">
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
