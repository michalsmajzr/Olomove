<script setup lang="ts">
import { loadAuthConfiguration } from '~/utils/authConfiguration'

const props = defineProps<{ provider: 'google' | 'facebook', signup?: boolean, link?: boolean }>()
const route = useRoute()
const config = useRuntimeConfig()
const initializing = ref(true)
const loading = ref(false)
const failed = ref(false)
const enabled = ref(false)
const csrfToken = ref('')
const providerName = computed(() => props.provider === 'google' ? 'Google' : 'Facebook')
const label = computed(() => props.link
  ? `Propojit ${providerName.value}`
  : `${props.signup ? 'Zaregistrovat' : 'Přihlásit'} se přes ${providerName.value}`)
const continuation = computed(() => {
  const intent = route.query.link
  return intent === 'google' || intent === 'facebook' || intent === 'accounts' ? intent : ''
})
let active = true

async function initialize() {
  initializing.value = true
  failed.value = false
  try {
    const settings = await loadAuthConfiguration<{ google: boolean, facebook: boolean, csrfToken: string }>(
      `${config.public.apiBase}/api/auth/external/configuration`
    )
    if (!active) return
    enabled.value = settings[props.provider]
    csrfToken.value = settings.csrfToken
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
  <div class="space-y-3 text-center">
    <div
      v-if="props.provider === 'google' && !props.link"
      class="flex items-center gap-3 text-sm text-slate-400"
    >
      <span class="h-px flex-1 bg-slate-200" />
      <span>nebo</span>
      <span class="h-px flex-1 bg-slate-200" />
    </div>
    <template v-if="failed">
      <p class="text-sm text-slate-500">
        Přihlášení se nepodařilo načíst.
      </p>
      <UButton
        label="Zkusit znovu"
        color="neutral"
        variant="outline"
        @click="initialize"
      />
    </template>
    <p
      v-else-if="!initializing && !enabled"
      class="text-sm text-slate-500"
    >
      Přihlášení přes {{ providerName }} zatím není nastavené.
    </p>
    <form
      v-else
      method="post"
      :action="`${config.public.apiBase}/api/auth/external/${props.provider}/start`"
      @submit="loading = true"
    >
      <input
        type="hidden"
        name="__RequestVerificationToken"
        :value="csrfToken"
      >
      <input
        type="hidden"
        name="link"
        :value="props.link ? 'true' : 'false'"
      >
      <input
        type="hidden"
        name="continueLink"
        :value="continuation"
      >
      <UButton
        type="submit"
        :icon="props.provider === 'google' ? 'i-simple-icons-google' : 'i-simple-icons-facebook'"
        :label="label"
        color="neutral"
        variant="outline"
        size="lg"
        block
        :loading="loading || initializing"
        :disabled="initializing || !csrfToken"
        class="cursor-pointer"
      />
    </form>
  </div>
</template>
