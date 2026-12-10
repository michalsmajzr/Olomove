<script setup lang="ts">
import { authRedirect } from '~/utils/authRedirect'
import { loadAuthConfiguration } from '~/utils/authConfiguration'
import { loadFacebookIdentity, type FacebookLoginResponse, type FacebookSdk } from '~/utils/facebookIdentity'

const props = defineProps<{ signup?: boolean, link?: boolean }>()
const route = useRoute()
const config = useRuntimeConfig()
const toast = useToast()
const loading = ref(false)
const initializing = ref(true)
const unavailable = ref(false)
const failed = ref(false)
let active = true
let csrfToken = ''
let sdk: FacebookSdk | undefined

async function authenticate(response: FacebookLoginResponse) {
  if (!active) return
  if (!response.authResponse?.accessToken) {
    loading.value = false
    return
  }
  try {
    const user = await $fetch<{ roles: string[] }>(`${config.public.apiBase}/api/auth/facebook${props.link ? '/link' : ''}`, {
      method: 'POST', credentials: 'include',
      headers: { 'X-CSRF-TOKEN': csrfToken },
      body: { credential: response.authResponse.accessToken }
    })
    if (active) {
      if (props.link) toast.add({ title: 'Facebook je propojený s vaším účtem.', color: 'success' })
      await navigateTo(authRedirect(user.roles, props.link ? undefined : route.query.link))
    }
  } catch (error: unknown) {
    if (!active) return
    const response = error as { data?: { code?: string, message?: string }, statusCode?: number }
    if (!props.link && response.data?.code === 'account_exists') {
      await navigateTo('/login?link=facebook')
      return
    }
    if (props.link && response.statusCode === 401) {
      await navigateTo('/login?link=facebook')
      return
    }
    toast.add({
      title: 'Přihlášení přes Facebook se nepodařilo',
      description: response.data?.message ?? 'Zkuste to prosím znovu.',
      color: 'error'
    })
  } finally {
    if (active) loading.value = false
  }
}

function login() {
  if (!sdk || loading.value) return
  loading.value = true
  // Open the popup directly in the click handler to avoid popup blocking.
  try {
    sdk.login(response => void authenticate(response), { scope: 'public_profile,email' })
  } catch {
    loading.value = false
    toast.add({ title: 'Facebook se nepodařilo otevřít. Zkuste to prosím znovu.', color: 'error' })
  }
}

async function initialize() {
  initializing.value = true
  failed.value = false
  unavailable.value = false
  try {
    const settings = await loadAuthConfiguration<{ appId?: string, graphApiVersion: string, csrfToken?: string }>(`${config.public.apiBase}/api/auth/facebook/configuration`)
    if (!active) return
    if (!settings.appId || !settings.csrfToken) {
      unavailable.value = true
      return
    }
    csrfToken = settings.csrfToken
    const facebook = await loadFacebookIdentity(settings.appId, settings.graphApiVersion)
    if (active) sdk = facebook
  } catch {
    if (active) failed.value = true
  } finally {
    if (active) initializing.value = false
  }
}

onMounted(initialize)
onBeforeUnmount(() => {
  active = false
})
</script>

<template>
  <div
    v-if="!unavailable"
    class="space-y-2 text-center"
  >
    <template v-if="failed">
      <p class="text-sm text-slate-500">
        Facebook se nepodařilo načíst.
      </p>
      <UButton
        label="Zkusit znovu"
        color="neutral"
        variant="outline"
        @click="initialize"
      />
    </template>
    <UButton
      v-else
      type="button"
      icon="i-simple-icons-facebook"
      :label="props.link ? 'Propojit Facebook' : props.signup ? 'Zaregistrovat se přes Facebook' : 'Přihlásit se přes Facebook'"
      color="neutral"
      variant="outline"
      size="lg"
      block
      :loading="loading || initializing"
      :disabled="initializing"
      class="cursor-pointer"
      @click="login"
    />
  </div>
</template>
